using Microsoft.Xna.Framework;
using System.Collections.Generic;

namespace Technolithic
{
    // Pastes the settings of a building onto the same buildings in the area.
    public sealed record CopyBuildingSettingsCommand(Rectangle Area, BuildingSaveData Settings) : IPlayerCommand
    {
        public bool Execute()
        {
            BuildingTemplate copiedBuildingTemplate = Engine.Instance.Buildings[Settings.BuildingTemplateName];

            // Коллекция во избежание повторного вставления копированных данных
            List<BuildingCmp> wasPastedBuildings = new List<BuildingCmp>();

            foreach (Tile tile in TileArea.Tiles(Area))
            {
                if(tile.Entity != null)
                {
                    switch(copiedBuildingTemplate.BuildingType)
                    {
                        case BuildingType.FarmPlot:
                            {
                                FarmPlot farmPlot = tile.Entity.GetCompletedBuilding<FarmPlot>();
                                if (farmPlot != null && farmPlot.IsWild == false
                                    && wasPastedBuildings.Contains(farmPlot) == false)
                                {
                                    wasPastedBuildings.Add(farmPlot);

                                    GameplayScene.Instance.MessageManager.ShowMessage($"+", farmPlot.Entity.Position);

                                    farmPlot.Irrigate = Settings.Irrigate;
                                    farmPlot.Fertilize = Settings.Fertilize;
                                }
                            }
                            break;
                        case BuildingType.AnimalPen:
                            {
                                AnimalPenBuildingCmp animalPenBuilding = tile.Entity.GetCompletedBuilding<AnimalPenBuildingCmp>();
                                if(animalPenBuilding != null
                                    && wasPastedBuildings.Contains(animalPenBuilding) == false
                                    && animalPenBuilding.BuildingTemplate == copiedBuildingTemplate)
                                {
                                    wasPastedBuildings.Add(animalPenBuilding);

                                    GameplayScene.Instance.MessageManager.ShowMessage($"+", animalPenBuilding.Entity.Position);

                                    foreach(var kvp in Settings.AnimalsFilters)
                                    {
                                        animalPenBuilding.SetAnimalFilter(
                                            AnimalTemplateDatabase.GetAnimalTemplateByName(kvp.Key),
                                            kvp.Value);
                                    }
                                }
                            }
                            break;
                        case BuildingType.Stockpile:
                            {
                                StorageBuildingCmp storage = tile.Entity.GetCompletedBuilding<StorageBuildingCmp>();
                                if(storage != null
                                    && wasPastedBuildings.Contains(storage) == false
                                    && storage.BuildingTemplate == copiedBuildingTemplate)
                                {
                                    wasPastedBuildings.Add(storage);

                                    GameplayScene.Instance.MessageManager.ShowMessage($"+", storage.Entity.Position);

                                    foreach (var kvp in Settings.StorageFilters)
                                    {
                                        if (ItemDatabase.GetItemById(kvp.Key) != null)
                                        {
                                            storage.SetItemFilter(ItemDatabase.GetItemById(kvp.Key), kvp.Value);
                                        }
                                    }

                                    storage.SetAllowanceMode(Settings.AllowanceMode);
                                    storage.CurrentCapacity = Settings.StorageCapacity;
                                    storage.SetPriority(Settings.StoragePriority);
                                }
                            }
                            break;
                        case BuildingType.Crafter:
                            {
                                CrafterBuildingCmp crafter = tile.Entity.GetCompletedBuilding<CrafterBuildingCmp>();
                                if (crafter != null
                                    && wasPastedBuildings.Contains(crafter) == false
                                    && crafter.BuildingTemplate == copiedBuildingTemplate)
                                {
                                    wasPastedBuildings.Add(crafter);

                                    GameplayScene.Instance.MessageManager.ShowMessage($"+", crafter.Entity.Position);

                                    foreach (var kvp in Settings.CraftingRecipesToCraft)
                                    {
                                        int craftingRecipeId = kvp.Key;
                                        int craftingRecipeCraftNumber = kvp.Value;

                                        if(crafter.Crafter.IdCraftingRecipePair.ContainsKey(craftingRecipeId))
                                        {
                                            CraftingRecipe craftingRecipe = crafter.Crafter.IdCraftingRecipePair[craftingRecipeId];

                                            crafter.SetCraftingRecipeV2(craftingRecipe, craftingRecipeCraftNumber);
                                        }
                                    }
                                }
                            }
                            break;
                    }
                }
            }

            return true;
        }
    }
}
