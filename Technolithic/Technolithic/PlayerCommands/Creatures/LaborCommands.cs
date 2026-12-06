using System.Collections.Generic;

namespace Technolithic
{
    public sealed record SetLaborPriorityCommand(int CreatureId, LaborType Labor, int Priority) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(CreatureId, out CreatureCmp creature) == false)
                return false;

            creature.SetLaborPriority(Labor, Priority);
            return true;
        }
    }

    // Pasted priorities of another creature.
    public sealed record SetLaborPrioritiesCommand(int CreatureId, IReadOnlyDictionary<LaborType, int> Priorities) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(CreatureId, out CreatureCmp creature) == false)
                return false;

            foreach (var kvp in Priorities)
            {
                creature.SetLaborPriority(kvp.Key, kvp.Value);
            }

            return true;
        }
    }
}
