using System;

namespace Technolithic
{
    // A* over a grid of cells. A step costs the time it takes: its length divided by the speed of the cell it enters,
    // so the path found is the fastest one.
    // One finder per map: every search reuses its nodes and heap and makes no garbage.
    public class PathFinder
    {
        public const int StraightStepLength = 1000;
        public const int DiagonalStepLength = 1414;

        // A cell of wall costs as much as ten steps around it.
        private const int StrengthCostPerValue = 100;

        // Top, bottom, left, right, then the diagonals: the order of Tile.GetAllNeighbourTiles.
        private static readonly int[] neighbourX = { 0, 0, -1, 1, -1, -1, 1, 1 };
        private static readonly int[] neighbourY = { -1, 1, 0, 0, -1, 1, -1, 1 };
        private const int FirstDiagonal = 4;

        private readonly IPathGrid grid;
        private readonly Node[,] nodes;
        private readonly Heap<Node> openSet;
        private int searchId;

        // Steps at the speed of the fastest cell in the game: the estimate of the rest of the path counts with them,
        // so it never exceeds the real time and the path stays the fastest.
        private readonly int fastestStraightStepCost;
        private readonly int fastestDiagonalStepCost;

        public PathFinder(IPathGrid grid, int fastestSpeedPercent)
        {
            this.grid = grid;

            nodes = new Node[grid.Width, grid.Height];

            for (int x = 0; x < grid.Width; x++)
            {
                for (int y = 0; y < grid.Height; y++)
                {
                    nodes[x, y] = new Node(x, y);
                }
            }

            openSet = new Heap<Node>(nodes.Length);

            fastestStraightStepCost = GetStepCost(StraightStepLength, fastestSpeedPercent);
            fastestDiagonalStepCost = GetStepCost(DiagonalStepLength, fastestSpeedPercent);
        }

        public static int GetStepCost(int stepLength, int speedPercent)
        {
            return stepLength * 100 / Math.Max(speedPercent, 1);
        }

        // Returns the last node of the path, the start node is the one without a parent; null if there is no path.
        // adjacent: the path ends next to the target instead of on it.
        public Node FindPath(int startX, int startY, int targetX, int targetY, bool adjacent)
        {
            return Search(startX, startY, targetX, targetY, adjacent, false);
        }

        // Goes through walls too, but around them when it can: for a creature stuck in a wall.
        public Node FindStrengthPath(int startX, int startY, int targetX, int targetY)
        {
            return Search(startX, startY, targetX, targetY, false, true);
        }

        private Node Search(int startX, int startY, int targetX, int targetY, bool adjacent, bool throughWalls)
        {
            if (IsInside(startX, startY) == false || IsInside(targetX, targetY) == false)
                return null;

            int straightEstimate = throughWalls ? StraightStepLength : fastestStraightStepCost;
            int diagonalEstimate = throughWalls ? DiagonalStepLength : fastestDiagonalStepCost;

            int search = BeginSearch();

            Node startNode = nodes[startX, startY];
            startNode.GCost = 0;
            startNode.HCost = Estimate(startX, startY, targetX, targetY, adjacent, straightEstimate, diagonalEstimate);
            startNode.Parent = null;
            Open(startNode, search);

            while (openSet.Count > 0)
            {
                Node currentNode = openSet.RemoveFirst();
                currentNode.ClosedSearch = search;

                if (IsTarget(currentNode.X, currentNode.Y, targetX, targetY, adjacent))
                    return currentNode;

                for (int i = 0; i < neighbourX.Length; i++)
                {
                    int x = currentNode.X + neighbourX[i];
                    int y = currentNode.Y + neighbourY[i];

                    if (IsInside(x, y) == false)
                        continue;

                    bool diagonal = i >= FirstDiagonal;

                    if (diagonal && IsClippingCorner(currentNode.X, currentNode.Y, x, y))
                        continue;

                    if (throughWalls == false && grid.IsWalkable(x, y) == false)
                        continue;

                    Node neighbourNode = nodes[x, y];

                    if (neighbourNode.ClosedSearch == search)
                        continue;

                    int stepLength = diagonal ? DiagonalStepLength : StraightStepLength;
                    int stepCost = throughWalls
                        ? stepLength + grid.GetStrengthValue(x, y) * StrengthCostPerValue
                        : GetStepCost(stepLength, grid.GetMovementSpeedPercent(x, y));

                    int newCost = currentNode.GCost + stepCost;
                    bool isOpen = neighbourNode.OpenSearch == search;

                    if (newCost < neighbourNode.GCost || isOpen == false)
                    {
                        neighbourNode.GCost = newCost;
                        neighbourNode.HCost = Estimate(x, y, targetX, targetY, adjacent, straightEstimate, diagonalEstimate);
                        neighbourNode.Parent = currentNode;

                        if (isOpen == false)
                            Open(neighbourNode, search);
                        else
                            openSet.UpdateItem(neighbourNode);
                    }
                }
            }

            return null;
        }

        private bool IsInside(int x, int y)
        {
            return (uint)x < (uint)grid.Width && (uint)y < (uint)grid.Height;
        }

        private bool IsTarget(int x, int y, int targetX, int targetY, bool adjacent)
        {
            if (adjacent == false)
                return x == targetX && y == targetY;

            int dx = Math.Abs(x - targetX);
            int dy = Math.Abs(y - targetY);

            if (dx > 1 || dy > 1 || dx + dy == 0)
                return false;

            return dx + dy == 1 || IsClippingCorner(x, y, targetX, targetY) == false;
        }

        // When the path ends next to the target, the estimate is to the nearest cell around it.
        private static int Estimate(int x, int y, int targetX, int targetY, bool adjacent, int straightCost, int diagonalCost)
        {
            int dx = Math.Abs(x - targetX);
            int dy = Math.Abs(y - targetY);

            if (adjacent)
            {
                dx = Math.Max(dx - 1, 0);
                dy = Math.Max(dy - 1, 0);
            }

            int diagonalSteps = Math.Min(dx, dy);
            int straightSteps = Math.Max(dx, dy) - diagonalSteps;

            return diagonalSteps * diagonalCost + straightSteps * straightCost;
        }

        private bool IsClippingCorner(int x, int y, int diagonalX, int diagonalY)
        {
            return grid.IsWalkable(diagonalX, y) == false || grid.IsWalkable(x, diagonalY) == false;
        }

        private int BeginSearch()
        {
            openSet.Clear();

            if (searchId == int.MaxValue)
            {
                foreach (Node node in nodes)
                {
                    node.OpenSearch = 0;
                    node.ClosedSearch = 0;
                }

                searchId = 0;
            }

            return ++searchId;
        }

        private void Open(Node node, int search)
        {
            node.OpenSearch = search;
            openSet.Add(node);
        }
    }
}
