namespace Technolithic
{
    public sealed class TilePathGrid : IPathGrid
    {
        private readonly Tile[,] tiles;

        public int Width { get; }
        public int Height { get; }

        public TilePathGrid(Tile[,] tiles)
        {
            this.tiles = tiles;

            Width = tiles.GetLength(0);
            Height = tiles.GetLength(1);
        }

        public Tile GetTile(int x, int y) => tiles[x, y];

        public bool IsWalkable(int x, int y) => tiles[x, y].IsWalkable;

        public int GetMovementSpeedPercent(int x, int y) => tiles[x, y].MovementSpeedPercent;

        public int GetStrengthValue(int x, int y) => tiles[x, y].StrengthValue;
    }
}
