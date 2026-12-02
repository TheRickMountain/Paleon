using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;

namespace Technolithic
{
    // The urgency action: the selected level, what it changes, and the colors shared by its buttons, frame and overlay
    public static class PriorityTool
    {
        // From level 1 (can wait) to level 9 (urgent)
        private static readonly Color[] colors =
        {
            new Color(70, 200, 90),
            new Color(115, 210, 80),
            new Color(160, 215, 70),
            new Color(205, 220, 65),
            new Color(245, 220, 60),
            new Color(245, 180, 55),
            new Color(240, 135, 50),
            new Color(235, 90, 45),
            new Color(225, 45, 40)
        };

        public static int SelectedLevel { get; set; } = InventoryPriority.DefaultLevel;
        public static bool ChangesPiles { get; set; } = true;
        public static bool ChangesBuildings { get; set; } = true;

        public static Color GetColor(int level)
        {
            return colors[Math.Clamp(level, InventoryPriority.MinLevel, InventoryPriority.MaxLevel) - InventoryPriority.MinLevel];
        }

        public static MyTexture GetIcon(int level)
        {
            return ResourceManager.GetTexture($"priority_{level}_icon");
        }

        // Buildings whose level changes something: what is brought to them first or where items are stored first
        public static Inventory GetBuildingInventory(Entity entity)
        {
            if (entity == null)
                return null;

            ConstructionSiteCmp site = entity.GetConstructionSite();

            if (site != null)
                return site.IsDestroyed || site.BuildingTemplate.BuildingRecipe.Count == 0 ? null : site.Inventory;

            BuildingCmp building = entity.GetCompletedBuilding();

            // Wild plants are farm plots too, but nobody brings them anything
            bool hasLevel = building is StorageBuildingCmp || building is CrafterBuildingCmp
                || (building is FarmPlot farmPlot && farmPlot.IsWild == false) || building is AnimalPenBuildingCmp;

            return hasLevel && building.IsDestroyed == false ? building.Inventory : null;
        }

        public static void Apply(Tile[,] tiles, TileItemStore tileItems)
        {
            HashSet<Inventory> changed = new HashSet<Inventory>();

            foreach (Tile tile in tiles)
            {
                if (ChangesPiles)
                    tileItems.GetPile(tile)?.SetLevel(SelectedLevel);

                if (ChangesBuildings)
                {
                    Inventory building = GetBuildingInventory(tile.Entity);

                    if (building != null && changed.Add(building))
                        building.SetLevel(SelectedLevel);
                }
            }
        }

        // "Stone pile: cleanup order 7"; null when the tile has nothing the tool changes
        public static string Describe(Tile tile, TileItemStore tileItems)
        {
            if (ChangesBuildings)
            {
                Inventory building = GetBuildingInventory(tile.Entity);

                if (building != null)
                {
                    string kind = building.BuildingCmp is StorageBuildingCmp ? "storage_fill_order" : "delivery_priority";
                    string name = building.BuildingCmp?.BuildingTemplate.Name ?? tile.Entity.GetConstructionSite().BuildingTemplate.Name;

                    return $"{name}: {Localization.GetLocalizedText(kind)} {building.Level}";
                }
            }

            if (ChangesPiles)
            {
                Inventory pile = tileItems.GetPile(tile);
                Item item = pile?.GetFirstItem();

                if (item != null)
                    return $"{item.Name}: {Localization.GetLocalizedText("cleanup_order")} {pile.Level}";
            }

            return null;
        }
    }
}
