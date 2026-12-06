using System;
using System.Collections.Generic;
using System.Linq;

namespace Technolithic
{
    // Saves before 1.8.0 store the species name as the animal's name, in the language the game was saved in.
    // A name that is the species name in no language was given by the player.
    public static class CustomAnimalNameMigration
    {
        public static void Apply(SaveData data, Func<string, IEnumerable<string>> getSpeciesNames)
        {
            foreach (CreatureSaveData creature in data.CreatureSaveDatas)
            {
                if (creature.CreatureType != CreatureType.Animal || creature.HasCustomName.HasValue)
                    continue;

                creature.HasCustomName = IsCustom(creature.Name, getSpeciesNames(creature.AnimalTemplateName));
            }
        }

        private static bool IsCustom(string name, IEnumerable<string> speciesNames)
        {
            return string.IsNullOrWhiteSpace(name) == false && speciesNames.Contains(name) == false;
        }
    }
}
