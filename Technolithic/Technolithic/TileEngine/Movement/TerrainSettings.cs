using Newtonsoft.Json.Linq;
using System;
using System.IO;

namespace Technolithic
{
    // What creatures walk on where nothing is built or plowed: Content/terrain.json.
    public sealed class TerrainSettings
    {
        public const string FileName = "terrain.json";

        public MovementSpeedSource Ground { get; }
        public MovementSpeedSource Water { get; }

        public TerrainSettings(MovementSpeedSource ground, MovementSpeedSource water)
        {
            Ground = ground;
            Water = water;
        }

        // getName turns a localization key into the name players see.
        public static TerrainSettings Parse(JObject json, Func<string, string> getName)
        {
            return new TerrainSettings(ParseTerrain(json, "ground", getName), ParseTerrain(json, "water", getName));
        }

        private static MovementSpeedSource ParseTerrain(JObject json, string key, Func<string, string> getName)
        {
            if (json[key] is not JObject terrain)
                throw new InvalidDataException($"{FileName}: {key} is missing");

            string source = $"{FileName} {key}";
            MovementSpeed speed = MovementSpeed.Parse(terrain["movementSpeed"], terrain["movementSpeedModifiers"], source);

            if (speed.Percent <= 0)
                throw new InvalidDataException($"{source}: movementSpeed must be above zero");

            if (terrain["name_key"].IsNullOrEmpty())
                throw new InvalidDataException($"{source}: name_key is missing");

            return new MovementSpeedSource(getName(terrain["name_key"].Value<string>()), speed);
        }
    }
}
