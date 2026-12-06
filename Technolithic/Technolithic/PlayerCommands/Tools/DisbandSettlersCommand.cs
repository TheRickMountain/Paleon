using System.Collections.Generic;

namespace Technolithic
{
    public sealed record DisbandSettlersCommand(IReadOnlyList<int> SettlerIds) : IPlayerCommand
    {
        public bool Execute()
        {
            foreach (int settlerId in SettlerIds)
            {
                if (GameplayScene.Entities.TryGet(settlerId, out SettlerCmp settler))
                {
                    settler.Disband();
                }
            }

            return true;
        }
    }
}
