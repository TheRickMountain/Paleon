using System;
using System.Collections.Generic;

namespace Technolithic
{
    // The speed of a tile: creatures walk on its floor, and a building standing on it can only slow them down.
    public static class MovementSpeedRules
    {
        public const int MinimumPercent = 10;

        public static int Calculate(MovementSpeed building, MovementSpeed floor, WeatherConditions weather)
        {
            int percent = floor.Get(weather);

            if (building.IsSet)
                percent = Math.Min(percent, building.Get(weather));

            return Math.Max(MinimumPercent, percent);
        }

        // Fills in what the speed is made of, for the tooltip, and returns the speed.
        // Only the slower of the building and the floor sets the speed, so only it is listed.
        public static int Explain(MovementSpeedSource building, MovementSpeedSource floor, WeatherConditions weather,
            List<MovementSpeedLine> lines)
        {
            lines.Clear();

            bool buildingIsSlower = building.Speed.IsSet && building.Speed.Get(weather) <= floor.Speed.Get(weather);

            AddLines(buildingIsSlower ? building : floor, weather, lines);

            return Calculate(building.Speed, floor.Speed, weather);
        }

        private static void AddLines(MovementSpeedSource source, WeatherConditions weather, List<MovementSpeedLine> lines)
        {
            lines.Add(MovementSpeedLine.ForSource(source.Name, source.Speed.Percent));

            foreach (WeatherModifier modifier in source.Speed.Modifiers)
            {
                if ((modifier.Condition & weather) != 0 && modifier.Change != 0)
                    lines.Add(MovementSpeedLine.ForWeather(modifier.Condition, modifier.Change));
            }
        }
    }

    // A floor or a building that sets the speed of a tile, with its name for the tooltip.
    public readonly struct MovementSpeedSource
    {
        public static MovementSpeedSource None { get; } = new MovementSpeedSource(null, MovementSpeed.NotSet);

        public string Name { get; }
        public MovementSpeed Speed { get; }

        public MovementSpeedSource(string name, MovementSpeed speed)
        {
            Name = name;
            Speed = speed;
        }
    }

    // A line of the speed tooltip: a floor or a building with its speed, or what the weather changes in it.
    public readonly struct MovementSpeedLine
    {
        public string SourceName { get; }
        public WeatherConditions Weather { get; }
        public int Percent { get; }

        public bool IsWeather => Weather != WeatherConditions.None;

        private MovementSpeedLine(string sourceName, WeatherConditions weather, int percent)
        {
            SourceName = sourceName;
            Weather = weather;
            Percent = percent;
        }

        public static MovementSpeedLine ForSource(string name, int percent) => new MovementSpeedLine(name, WeatherConditions.None, percent);

        public static MovementSpeedLine ForWeather(WeatherConditions weather, int change) => new MovementSpeedLine(null, weather, change);
    }
}
