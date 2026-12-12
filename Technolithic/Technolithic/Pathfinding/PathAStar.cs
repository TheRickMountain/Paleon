using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Technolithic
{
    public static class PathAStar
    {

        private static TilePathGrid grid;
        private static PathFinder pathFinder;

        public static void Initialize(Tile[,] tiles, int fastestSpeedPercent)
        {
            grid = new TilePathGrid(tiles);
            pathFinder = new PathFinder(grid, fastestSpeedPercent);
        }

        public static TilePath CreateStrengthPath(Tile startTile, Tile targetTile)
        {
            Node lastNode = pathFinder.FindStrengthPath(startTile.X, startTile.Y, targetTile.X, targetTile.Y);

            if (lastNode == null)
                return null;

            return new TilePath(RetracePath(lastNode), targetTile, false);
        }

        public static TilePath CreatePath(Tile startTile, Tile targetTile, bool adjacent)
        {
            Node lastNode = pathFinder.FindPath(startTile.X, startTile.Y, targetTile.X, targetTile.Y, adjacent);

            if (lastNode == null)
                return null;

            return new TilePath(RetracePath(lastNode), targetTile, adjacent);
        }

        // From the last tile back to the first step, without the start tile.
        private static List<Tile> RetracePath(Node lastNode)
        {
            List<Tile> path = new List<Tile>();

            for (Node node = lastNode; node.Parent != null; node = node.Parent)
            {
                path.Add(grid.GetTile(node.X, node.Y));
            }

            return path;
        }

    }
}
