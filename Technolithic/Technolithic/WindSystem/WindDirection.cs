namespace Technolithic
{
    // Saved as a number, so the values must not change
    public enum WindDirection
    {
        Right = 0,
        Left = 1
    }

    public static class WindDirectionExtensions
    {
        public static float Sign(this WindDirection direction)
        {
            return direction == WindDirection.Left ? -1 : 1;
        }

        public static WindDirection Opposite(this WindDirection direction)
        {
            return direction == WindDirection.Left ? WindDirection.Right : WindDirection.Left;
        }
    }
}
