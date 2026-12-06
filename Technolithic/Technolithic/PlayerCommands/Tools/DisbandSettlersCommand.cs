using System.Collections.Generic;

namespace Technolithic
{
    public sealed record DisbandSettlersCommand(IReadOnlyList<SettlerCmp> Settlers) : IPlayerCommand
    {
        public bool Execute()
        {
            foreach (var settler in Settlers)
            {
                settler.Disband();
            }

            return true;
        }
    }
}
