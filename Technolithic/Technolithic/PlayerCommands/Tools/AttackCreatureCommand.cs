using System.Collections.Generic;

namespace Technolithic
{
    public sealed record AttackCreatureCommand(IReadOnlyList<SettlerCmp> Settlers, CreatureCmp Target) : IPlayerCommand
    {
        public bool Execute()
        {
            if (Target == null || Target.Movement == null)
                return false;

            foreach (var settler in Settlers)
            {
                if (settler.OccupiedTile != null)
                {
                    settler.OccupiedTile.OccupiedBy = null;
                    settler.OccupiedTile = null;
                }

                settler.SetLabor(new AttackLabor(Target));
            }

            return true;
        }
    }
}
