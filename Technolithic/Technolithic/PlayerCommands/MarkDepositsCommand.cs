using Microsoft.Xna.Framework;

namespace Technolithic
{
    // Gathering (no tool) or mining (pick) of the deposits in the area.
    public sealed record MarkDepositsCommand(Rectangle Area, ToolType RequiredTool) : IPlayerCommand
    {
        public bool Execute()
        {
            foreach (Tile tile in TileArea.Tiles(Area))
            {
                if (tile.Entity != null)
                {
                    DepositCmp deposit = tile.Entity.Get<DepositCmp>();
                    if (deposit != null && deposit.IsMarkedToObtain == false &&
                        deposit.BuildingTemplate.Deposit.RequiredToolType == RequiredTool)
                    {
                        deposit.IsMarkedToObtain = true;
                    }
                }
            }

            return true;
        }
    }
}
