using System;
using System.Collections.Generic;
using System.Linq;

namespace Technolithic
{
    // Saves before 1.8.0 have no entity ids: creatures were linked by Guid (a pet to its owner, settlers to huts).
    // Ids are given in load order, buildings first, and the links are moved to them.
    public static class EntityIdMigration
    {
#pragma warning disable CS0618 // the Guid fields exist only for this migration
        public static void Apply(SaveData data)
        {
            if (data.NextEntityId != 0)
                return;

            int nextId = 1;
            Dictionary<Guid, int> creatureIds = new Dictionary<Guid, int>();

            foreach (BuildingSaveData building in data.BuildingSaveDatas)
            {
                building.EntityId = nextId++;
            }

            foreach (CreatureSaveData creature in data.CreatureSaveDatas)
            {
                creature.EntityId = nextId++;

                if (creature.Id is Guid guid && guid != Guid.Empty)
                {
                    creatureIds.TryAdd(guid, creature.EntityId);
                }
            }

            foreach (CreatureSaveData creature in data.CreatureSaveDatas)
            {
                creature.ChildEntityId = GetCreatureId(creatureIds, creature.ChildId);
            }

            foreach (BuildingSaveData building in data.BuildingSaveDatas)
            {
                if (building.HutAssignedCreatureIds == null && building.HutAssignedCreatures != null)
                {
                    building.HutAssignedCreatureIds = building.HutAssignedCreatures
                        .Select(guid => GetCreatureId(creatureIds, guid))
                        .ToList();
                }
            }

            data.NextEntityId = nextId;
        }
#pragma warning restore CS0618

        private static int GetCreatureId(Dictionary<Guid, int> creatureIds, Guid? guid)
        {
            return guid is Guid value && creatureIds.TryGetValue(value, out int id) ? id : 0;
        }
    }
}
