namespace Technolithic
{
    // What the path search needs to know about a map, so that it doesn't depend on tiles.
    public interface IPathGrid
    {
        int Width { get; }
        int Height { get; }

        bool IsWalkable(int x, int y);

        int GetMovementSpeedPercent(int x, int y);

        // How hard it is to break through the cell, for a creature stuck in a wall.
        int GetStrengthValue(int x, int y);
    }
}
