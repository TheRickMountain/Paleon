using System.Collections.Generic;

namespace Technolithic
{
    public sealed record SetLaborPriorityCommand(CreatureCmp Creature, LaborType Labor, int Priority) : IPlayerCommand
    {
        public bool Execute()
        {
            Creature.SetLaborPriority(Labor, Priority);
            return true;
        }
    }

    // Pasted priorities of another creature.
    public sealed record SetLaborPrioritiesCommand(CreatureCmp Creature, IReadOnlyDictionary<LaborType, int> Priorities) : IPlayerCommand
    {
        public bool Execute()
        {
            foreach (var kvp in Priorities)
            {
                Creature.SetLaborPriority(kvp.Key, kvp.Value);
            }

            return true;
        }
    }
}
