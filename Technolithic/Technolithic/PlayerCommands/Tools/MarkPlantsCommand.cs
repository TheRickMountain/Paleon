using Microsoft.Xna.Framework;

namespace Technolithic
{
    // Harvesting the plants that need the tool, or removing them completely.
    public sealed record MarkPlantsCommand(Rectangle Area, ToolType Tool, bool Completely) : IPlayerCommand
    {
        public bool Execute()
        {
            foreach (Tile tile in TileArea.Tiles(Area))
            {
                if (tile.Entity != null)
                {
                    FarmPlot plant = tile.Entity.GetCompletedBuilding<FarmPlot>();
                    if (plant != null && plant.PlantData.ToolType == Tool)
                    {
                        if (Completely)
                        {
                            plant.Chop = true;
                        }
                        else
                        {
                            plant.Harvest = true;
                        }
                    }
                }
            }

            return true;
        }
    }
}
