using Microsoft.Xna.Framework;

namespace Technolithic
{
    // Cancels construction sites and removes harvest, chop, obtain and destruct marks in the area.
    public sealed record CancelMarksCommand(Rectangle Area) : IPlayerCommand
    {
        public bool Execute()
        {
            foreach (Tile tile in TileArea.Tiles(Area))
            {
                ConstructionSiteCmp constructionSite = tile.Entity.GetConstructionSite();
                BuildingCmp building = tile.Entity.GetCompletedBuilding();

                if (constructionSite != null)
                {
                    constructionSite.Cancel();
                }
                else if (building != null)
                {
                    if(building is FarmPlot)
                    {
                        FarmPlot farmPlot = building as FarmPlot;
                        if(farmPlot.Chop)
                        {
                            farmPlot.Chop = false;
                        }

                        if(farmPlot.Harvest)
                        {
                            farmPlot.Harvest = false;
                        }
                    }
                    else if(building is DepositCmp)
                    {
                        DepositCmp deposit = building as DepositCmp;
                        deposit.IsMarkedToObtain = false;
                    }

                    building.Destruct = false;
                }
            }

            return true;
        }
    }
}
