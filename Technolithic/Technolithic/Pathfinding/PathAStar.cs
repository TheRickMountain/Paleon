using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Technolithic
{
    public static class PathAStar
    {

        public static PathTileGraph<Tile> PathTileGraph { get; private set; }

        // Shared by all searches: a new heap of the map size for every search was the biggest source of garbage.
        private static Heap<Node<Tile>> openSet;
        private static int searchId;

        public static void Initialize(PathTileGraph<Tile> pathTileGraph)
        {
            PathTileGraph = pathTileGraph;

            openSet = new Heap<Node<Tile>>(pathTileGraph.Count);
            searchId = 0;
        }

        public static TilePath CreateStrengthPath(Tile startTile, Tile targetTile)
        {
            Node<Tile> startNode = GetNode(startTile);
            Node<Tile> targetNode = GetNode(targetTile);

            if (startNode == null || targetNode == null)
            {
                Console.WriteLine("Node hasn't start or end tile");
                return null;
            }

            int search = BeginSearch();
            Open(startNode, search);

            while (openSet.Count > 0)
            {
                Node<Tile> currentNode = openSet.RemoveFirst();
                currentNode.ClosedSearch = search;

                if (currentNode.Equals(targetNode))
                {
                    return new TilePath(RetracePath(startNode, currentNode), targetTile, false);
                }

                foreach (Tile n in currentNode.Data.GetAllNeighbourTiles())
                {
                    Node<Tile> neighbourNode = GetNode(n);

                    if (IsClippingCorner(currentNode.Data, n))
                        continue;

                    if (neighbourNode.ClosedSearch == search)
                        continue;

                    bool isOpen = neighbourNode.OpenSearch == search;
                    int newMovementCostToNeighbour = currentNode.GCost + GetDistance(currentNode, neighbourNode) + neighbourNode.Data.StrengthValue;
                    if (newMovementCostToNeighbour < neighbourNode.GCost || !isOpen)
                    {
                        neighbourNode.GCost = newMovementCostToNeighbour;
                        neighbourNode.HCost = GetDistance(neighbourNode, targetNode);
                        neighbourNode.Parent = currentNode;

                        if (!isOpen)
                            Open(neighbourNode, search);
                        else
                            openSet.UpdateItem(neighbourNode);
                    }
                }
            }

            return null;
        }

        public static TilePath CreatePath(Tile startTile, Tile targetTile, bool adjacent)
        {
            Node<Tile> startNode = GetNode(startTile);
            Node<Tile> targetNode = GetNode(targetTile);

            if (startNode == null || targetNode == null)
            {
                Console.WriteLine("Node hasn't start or end tile");
                return null;
            }

            int search = BeginSearch();
            Open(startNode, search);

            while (openSet.Count > 0)
            {
                Node<Tile> currentNode = openSet.RemoveFirst();
                currentNode.ClosedSearch = search;

                if (currentNode.Equals(targetNode))
                {
                    return new TilePath(RetracePath(startNode, currentNode), targetTile, adjacent);
                }

                foreach (Tile n in currentNode.Data.GetAllNeighbourTiles())
                {
                    Node<Tile> neighbourNode = GetNode(n);

                    if (IsClippingCorner(currentNode.Data, n))
                        continue;

                    if (adjacent)
                    {
                        if (neighbourNode.Equals(targetNode))
                        {
                            return new TilePath(RetracePath(startNode, currentNode), targetTile, adjacent);
                        }
                    }

                    if (!n.IsWalkable)
                        continue;

                    if (neighbourNode.ClosedSearch == search)
                        continue;

                    bool isOpen = neighbourNode.OpenSearch == search;
                    int newMovementCostToNeighbour = currentNode.GCost + GetDistance(currentNode, neighbourNode) + (100 - neighbourNode.Data.MovementSpeedPercent);
                    if (newMovementCostToNeighbour < neighbourNode.GCost || !isOpen)
                    {
                        neighbourNode.GCost = newMovementCostToNeighbour;
                        neighbourNode.HCost = GetDistance(neighbourNode, targetNode);
                        neighbourNode.Parent = currentNode;

                        if (!isOpen)
                            Open(neighbourNode, search);
                        else
                            openSet.UpdateItem(neighbourNode);
                    }
                }
            }

            return null;
        }

        private static Node<Tile> GetNode(Tile tile)
        {
            Node<Tile>[,] nodes = PathTileGraph.Nodes;

            if (tile.X < 0 || tile.Y < 0 || tile.X >= nodes.GetLength(0) || tile.Y >= nodes.GetLength(1))
                return null;

            return nodes[tile.X, tile.Y];
        }

        private static int BeginSearch()
        {
            openSet.Clear();

            if (searchId == int.MaxValue)
            {
                foreach (Node<Tile> node in PathTileGraph.Nodes)
                {
                    node.OpenSearch = 0;
                    node.ClosedSearch = 0;
                }

                searchId = 0;
            }

            return ++searchId;
        }

        private static void Open(Node<Tile> node, int search)
        {
            node.OpenSearch = search;
            openSet.Add(node);
        }

        private static List<Tile> RetracePath(Node<Tile> startNode, Node<Tile> endNode)
        {
            List<Tile> path = new List<Tile>();
            Node<Tile> currentNode = endNode;

            while (!currentNode.Equals(startNode))
            {
                path.Add(currentNode.Data);
                currentNode = currentNode.Parent;
            }

            return path;
        }

        private static int GetDistance(Node<Tile> nodeA, Node<Tile> nodeB)
        {
            int dstX = Math.Abs(nodeA.Data.X - nodeB.Data.X);
            int dstY = Math.Abs(nodeA.Data.Y - nodeB.Data.Y);

            if (dstX > dstY)
                return 14 * dstY + 10 * (dstX - dstY);

            return 14 * dstX + 10 * (dstY - dstX);
        }

        private static bool IsClippingCorner(Tile curr, Tile neigh)
        {
            int dX = curr.X - neigh.X;
            int dY = curr.Y - neigh.Y;

            if (Math.Abs(dX) + Math.Abs(dY) == 2)
            {
                Tile firstTile;

                if (dX < 0)
                    firstTile = curr.RightTile;
                else
                    firstTile = curr.LeftTile;

                if (!firstTile.IsWalkable)
                    return true;

                Tile secondTile;

                if (dY < 0)
                    secondTile = curr.BottomTile;
                else
                    secondTile = curr.TopTile;

                if (!secondTile.IsWalkable)
                    return true;
            }

            return false;
        }

    }
}
