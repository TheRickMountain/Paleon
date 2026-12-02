using Newtonsoft.Json;
using System.Collections.Generic;
using System.IO;

namespace Technolithic
{
    // Content/tooltips.json: tooltip name -> its blocks, top to bottom
    public static class TooltipDatabase
    {
        public const string FileName = "tooltips.json";

        private static readonly JsonSerializerSettings settings = new JsonSerializerSettings
        {
            // A misspelled field would silently do nothing
            MissingMemberHandling = MissingMemberHandling.Error
        };

        private static Dictionary<string, List<TooltipBlockData>> tooltips = new Dictionary<string, List<TooltipBlockData>>();

        public static void Initialize(string contentDirectory)
        {
            tooltips = Parse(File.ReadAllText(Path.Combine(contentDirectory, FileName)));
        }

        public static Dictionary<string, List<TooltipBlockData>> Parse(string json)
        {
            Dictionary<string, List<TooltipBlockData>> parsed;

            try
            {
                parsed = JsonConvert.DeserializeObject<Dictionary<string, List<TooltipBlockData>>>(json, settings);
            }
            catch (JsonException exception)
            {
                throw new InvalidDataException($"{FileName}: {exception.Message}", exception);
            }

            parsed ??= new Dictionary<string, List<TooltipBlockData>>();

            foreach (var (name, blocks) in parsed)
            {
                if (blocks == null || blocks.Count == 0)
                    throw new InvalidDataException($"{FileName}: tooltip \"{name}\" has no blocks");

                for (int i = 0; i < blocks.Count; i++)
                    blocks[i].Validate($"{FileName}: tooltip \"{name}\", block {i + 1}");
            }

            return parsed;
        }

        public static bool Contains(string name)
        {
            return tooltips.ContainsKey(name);
        }

        // New blocks every time: pictures keep their own frames
        public static List<TooltipBlock> CreateBlocks(string name)
        {
            if (tooltips.TryGetValue(name, out List<TooltipBlockData> blocksData) == false)
                throw new KeyNotFoundException($"{FileName} has no tooltip \"{name}\"");

            List<TooltipBlock> blocks = new List<TooltipBlock>(blocksData.Count);

            foreach (TooltipBlockData blockData in blocksData)
                blocks.Add(blockData.CreateBlock());

            return blocks;
        }
    }
}
