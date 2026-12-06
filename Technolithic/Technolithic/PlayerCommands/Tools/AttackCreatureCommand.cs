using System.Collections.Generic;

namespace Technolithic
{
    public sealed record AttackCreatureCommand(IReadOnlyList<int> SettlerIds, int TargetId) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(TargetId, out CreatureCmp target) == false || target.Movement == null)
                return false;

            foreach (int settlerId in SettlerIds)
            {
                if (GameplayScene.Entities.TryGet(settlerId, out SettlerCmp settler) == false)
                    continue;

                if (settler.OccupiedTile != null)
                {
                    settler.OccupiedTile.OccupiedBy = null;
                    settler.OccupiedTile = null;
                }

                settler.SetLabor(new AttackLabor(target));
            }

            return true;
        }
    }
}
