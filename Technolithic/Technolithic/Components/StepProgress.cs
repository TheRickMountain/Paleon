using System;

namespace Technolithic
{
    // How far a creature has gone into its step to the next tile, in whole units: the same in every run and at every game speed.
    // What goes past the end of a step is kept for the next one, so a step doesn't round up to whole ticks.
    public struct StepProgress
    {
        public const int StraightStepUnits = 60000;
        public const int DiagonalStepUnits = 84853;

        private const int UnitsPerTickAtOneTilePerSecond = StraightStepUnits / SimulationClock.TicksPerSecond;

        public int Units { get; private set; }

        public static int GetStepUnits(int dx, int dy)
        {
            return dx != 0 && dy != 0 ? DiagonalStepUnits : StraightStepUnits;
        }

        // tilesPerSecond: the speed of the creature; speedPercent: the speed of the tile it steps on.
        public static int GetUnitsPerTick(float tilesPerSecond, int speedPercent)
        {
            int unitsAtFullSpeed = (int)MathF.Round(tilesPerSecond * UnitsPerTickAtOneTilePerSecond);

            return unitsAtFullSpeed * speedPercent / 100;
        }

        // Returns true when the step is done.
        public bool Advance(int unitsPerTick, int stepUnits)
        {
            Units += unitsPerTick;

            if (Units < stepUnits)
                return false;

            Units -= stepUnits;
            return true;
        }

        public float GetFraction(int stepUnits)
        {
            return Units / (float)stepUnits;
        }

        public void Reset()
        {
            Units = 0;
        }
    }
}
