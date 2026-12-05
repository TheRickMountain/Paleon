namespace Technolithic
{
    public class WindSettings
    {
        // Wind strength units per second at which the wind turns to the new day's wind
        public float ChangeRate { get; set; }

        // Chance that the wind turns to the other side when a new day starts
        public float DirectionFlipChance { get; set; }

        // Pixels per second at full wind strength
        public float SmokeDrift { get; set; }

        public GustSettings Gusts { get; set; }

        public SwaySettings Sway { get; set; }
    }

    public class GustSettings
    {
        // How much gusts strengthen or weaken the whole wind: 0.3 is ±30%
        public float Strength { get; set; }

        // Gusts per second, roughly
        public float Frequency { get; set; }

        // Pixels across a gust patch running over fields and forests
        public float PatchSize { get; set; }

        // Pixels per second the patches travel at full wind strength
        public float PatchSpeed { get; set; }

        // How fast the patches change their shape
        public float PatchEvolution { get; set; }
    }

    public class SwaySettings
    {
        // Part of the amplitude that sprites always lean downwind; gust patches add the rest
        public float Lean { get; set; }

        // How far sprites swing back and forth around their lean: 0.6 is ±60%
        public float Swing { get; set; }

        // Pixels between two crests of the swing waves
        public float WaveLength { get; set; }

        // Swings per second at full wind strength
        public float WaveFrequency { get; set; }
    }
}
