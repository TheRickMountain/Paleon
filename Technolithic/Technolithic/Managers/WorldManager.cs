using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Technolithic
{
    public class WorldManager
    {
        public StorageManager StorageManager { get; private set; }
        public LaborManager LaborManager { get; private set; }

        private BuildingManager buildingManager;

        public ItemsDecayer ItemsDecayer { get; private set; }

        // Сюда попадают предметы которые хоть раз были на тайле
        private Dictionary<Item, bool> openedItemsDictionary = new Dictionary<Item,bool>();
        private Dictionary<Item, bool> visibleItemsDictionary = new Dictionary<Item, bool>();

        public Action<Item> OnItemOpenedCallback { get; set; }
        public Action<Item, bool> ItemVisibilityChanged { get; set; }

        private Dictionary<CraftingRecipe, bool> openedCraftingRecipes = new Dictionary<CraftingRecipe, bool>();

        private List<AttackInfo> attackInfos;

        public List<HutBuildingCmp> HutBuildingsV2 { get; set; } = new List<HutBuildingCmp>();
        public List<FishingPlaceCmp> FishingPlaceBuildings { get; set; } = new List<FishingPlaceCmp>();
        public List<FishTrap> FishTrapBuildings { get; set; } = new List<FishTrap>();
        public List<BeeHiveBuildingCmp> BeeHiveBuildings { get; set; } = new List<BeeHiveBuildingCmp>();
        public List<BuildingCmp> FuelConsumerBuildings { get; set; } = new List<BuildingCmp>();
        public List<DepositCmp> GatherableDeposits { get; set; } = new List<DepositCmp>();
        public List<DepositCmp> MineableDeposits { get; set; } = new List<DepositCmp>();
        public List<AnimalPenBuildingCmp> AnimalPenBuildings { get; set; } = new List<AnimalPenBuildingCmp>();

        public HashSet<AnimalCmp> AnimalsToDomesticate { get; set; } = new HashSet<AnimalCmp>();
        public HashSet<AnimalCmp> AnimalsToHunt { get; set; } = new HashSet<AnimalCmp>();

        public Dictionary<LaborType, List<CrafterBuildingCmp>> CrafterBuildings { get; set; } = new Dictionary<LaborType, List<CrafterBuildingCmp>>();

        public Dictionary<LaborType, List<CrafterBuildingCmp>> AutoCrafterBuildings { get; set; } = new Dictionary<LaborType, List<CrafterBuildingCmp>>();

        public List<CreaturePoweredEnergySource> CreaturePoweredEnergySources { get; set; } = new();

        public int TotalSettlersCount { get; private set; } = 0;

        public int WildAnimalsNumber { get; set; } = 0;
        public int DomesticatedAnimalsNumber { get; set; } = 0;


        public List<Item> SettlerBeverageRation = new List<Item>();
        public Dictionary<Item, bool> NewSettlerFoodRationFilters = new Dictionary<Item, bool>();

        
        // Коллекция тайлов имеющих предметы
        public Dictionary<int, Dictionary<Item, List<Inventory>>> TilesThatHaveItems { get; private set; } = new Dictionary<int, Dictionary<Item, List<Inventory>>>();
        // Коллекция складов имеющих свободное место для предметов
        public Dictionary<int, List<BuildingCmp>> BuildingsToDestruct { get; private set; } = new Dictionary<int, List<BuildingCmp>>();
        // Коллекция складов имеющих предметы
        public Dictionary<Item, List<Inventory>> StoragesThatHaveItemsV2 {get; private set; } = new Dictionary<Item, List<Inventory>>();
        
        private HaulLabor haulLabor = new HaulLabor();
        private DestructLabor destructLabor = new DestructLabor();
        private SupplyLabor supplyLabor = new SupplyLabor();
        private FishLabor fishLabor = new FishLabor();
        private EmptyFishTrapLabor emptyFishTrapLabor = new EmptyFishTrapLabor();
        private EmptyBeeHiveLabor emptyBeeHiveLabor = new EmptyBeeHiveLabor();
        private SupplyFuelLabor supplyFuelLabor = new SupplyFuelLabor();
        private GatherLabor gatherLabor = new GatherLabor();
        private MineLabor mineLabor = new MineLabor();
        private CleanAnimalPenLabor cleanAnimalPenLabor = new CleanAnimalPenLabor();
        private AnimalDomesticateLabor animalDomesticateLabor = new AnimalDomesticateLabor();
        private SettlerHuntLabor settlerHuntLabor = new SettlerHuntLabor();
        private EnergyProductionLabor energyProductionLabor = new EnergyProductionLabor();

        public Action<int> CbOnSettlersCountChanged { get; set; }

        public List<Tile> HomeArea = new List<Tile>();

        public Dictionary<Item, HashSet<CrafterBuildingCmp>> CraftersSortedByMainItems { get; set; } = new Dictionary<Item, HashSet<CrafterBuildingCmp>>();

        public List<Item> CraftersOpenedItems { get; set; } = new List<Item>();

        public WorldManager(WorldManagerSaveData saveData)
        {
            ItemsDecayer = new ItemsDecayer();
            StorageManager = new StorageManager();
            LaborManager = new LaborManager();
            buildingManager = new BuildingManager();

            LaborManager.Add(haulLabor);

            destructLabor.Repeat = true;
            destructLabor.IsMultiCreatureLabor = true;
            LaborManager.Add(destructLabor);

            LaborManager.Add(supplyLabor);

            fishLabor.Repeat = true;
            fishLabor.IsMultiCreatureLabor = true;
            LaborManager.Add(fishLabor);

            emptyFishTrapLabor.Repeat = true;
            emptyFishTrapLabor.IsMultiCreatureLabor = true;
            LaborManager.Add(emptyFishTrapLabor);

            emptyBeeHiveLabor.Repeat = true;
            emptyBeeHiveLabor.IsMultiCreatureLabor = true;
            LaborManager.Add(emptyBeeHiveLabor);

            supplyFuelLabor.Repeat = true;
            supplyFuelLabor.IsMultiCreatureLabor = true;
            LaborManager.Add(supplyFuelLabor);

            gatherLabor.Repeat = true;
            gatherLabor.IsMultiCreatureLabor = true;
            LaborManager.Add(gatherLabor);

            mineLabor.Repeat = true;
            mineLabor.IsMultiCreatureLabor = true;
            LaborManager.Add(mineLabor);

            cleanAnimalPenLabor.Repeat = true;
            cleanAnimalPenLabor.IsMultiCreatureLabor = true;
            LaborManager.Add(cleanAnimalPenLabor);

            animalDomesticateLabor.Repeat = true;
            animalDomesticateLabor.IsMultiCreatureLabor = true;
            LaborManager.Add(animalDomesticateLabor);

            settlerHuntLabor.Repeat = true;
            settlerHuntLabor.IsMultiCreatureLabor = true;
            LaborManager.Add(settlerHuntLabor);

            energyProductionLabor.Repeat = true;
            energyProductionLabor.IsMultiCreatureLabor= true;
            LaborManager.Add(energyProductionLabor);

            // Создание CraftLabor на основе LaborType крафтеров
            foreach (var kvp in Engine.Instance.Buildings)
            {
                if (kvp.Value.BuildingType == BuildingType.Crafter)
                {
                    Crafter crafter = kvp.Value.Crafter;

                    if (CrafterBuildings.ContainsKey(crafter.LaborType) == false)
                    {
                        CrafterBuildings.Add(crafter.LaborType, new List<CrafterBuildingCmp>());

                        CraftLabor craftLabor = new CraftLabor(crafter.LaborType);
                        craftLabor.Repeat = true;
                        craftLabor.IsMultiCreatureLabor = true;
                        LaborManager.Add(craftLabor);
                    }

                    if (AutoCrafterBuildings.ContainsKey(crafter.LaborType) == false)
                    {
                        AutoCrafterBuildings.Add(crafter.LaborType, new List<CrafterBuildingCmp>());

                        PrepareCrafterLabor prepareCrafterLabor = new PrepareCrafterLabor(crafter.LaborType);
                        prepareCrafterLabor.Repeat = true;
                        prepareCrafterLabor.IsMultiCreatureLabor = true;
                        LaborManager.Add(prepareCrafterLabor);
                    }
                }
            }

            attackInfos = new List<AttackInfo>();

            foreach(var kvp in ItemDatabase.Items)
            {
                openedItemsDictionary.Add(kvp.Value, false);
                visibleItemsDictionary.Add(kvp.Value, true);
            }

            foreach(var food in Engine.Instance.SettlerRation)
            {
                NewSettlerFoodRationFilters.Add(food, true);
            }

            if (saveData != null)
            {
                foreach (var itemId in saveData.OpenedItems)
                {
                    Item item = ItemDatabase.GetItemById(itemId);

                    if (item == null)
                        continue;

                    openedItemsDictionary[item] = true;
                }

                if (saveData.HiddenItems != null)
                {
                    foreach (var itemId in saveData.HiddenItems)
                    {
                        Item item = ItemDatabase.GetItemById(itemId);

                        if (item == null)
                            continue;

                        visibleItemsDictionary[item] = false;
                    }
                }

                if (saveData.NewSettlersFoodRationFilters != null)
                {
                    foreach (var kvp in saveData.NewSettlersFoodRationFilters)
                    {
                        Item item = ItemDatabase.GetItemById(kvp.Key);

                        if (item == null)
                            continue;

                        if (NewSettlerFoodRationFilters.ContainsKey(item) == false)
                            continue;

                        NewSettlerFoodRationFilters[item] = kvp.Value;
                    }
                }
            }

            SettlerBeverageRation.Add(ItemDatabase.GetItemByName("pot_of_wine"));
            SettlerBeverageRation.Add(ItemDatabase.GetItemByName("pot_of_beer"));
            SettlerBeverageRation.Add(ItemDatabase.GetItemByName("pot_of_mead"));

            TilesThatHaveItems.Add(0, new Dictionary<Item, List<Inventory>>());
            BuildingsToDestruct.Add(0, new List<BuildingCmp>());

            foreach(var kvp in ItemDatabase.Items)
            {
                CraftersSortedByMainItems.Add(kvp.Value, new HashSet<CrafterBuildingCmp>());
            }
        }

        public void AddCreature(CreatureCmp creatureCmp)
        {
            creatureCmp.OnCreatureDieCallback += RemoveCreature;

            if (creatureCmp.CreatureType == CreatureType.Settler)
            {
                TotalSettlersCount++;
                CbOnSettlersCountChanged?.Invoke(TotalSettlersCount);
            }
        }

        private void RemoveCreature(CreatureCmp creatureCmp)
        {
            creatureCmp.OnCreatureDieCallback -= RemoveCreature;

            if (creatureCmp.CreatureType == CreatureType.Settler)
            {
                TotalSettlersCount--;
                CbOnSettlersCountChanged?.Invoke(TotalSettlersCount);
            }
        }

        public bool IsItemOpened(Item item)
        {
            if (item == null)
            {
                return false;
            }

            return openedItemsDictionary[item];
        }

        public bool IsItemVisible(Item item)
        {
            if(item == null)
            {
                return false;
            }

            return visibleItemsDictionary[item];
        }

        public Item GetRandomOpenedItem()
        {
            int openedItemsAmount = openedItemsDictionary.Count(x => x.Value);

            if (openedItemsAmount == 0)
            {
                return null;
            }

            return openedItemsDictionary.Where(x => x.Value)
                .ElementAt(MyRandom.Range(0, openedItemsAmount)).Key;
        }

        public void ShowItem(Item item)
        {
            if (visibleItemsDictionary[item])
                return;

            visibleItemsDictionary[item] = true;

            ItemVisibilityChanged?.Invoke(item, true);
        }

        public void HideItem(Item item)
        {
            if (visibleItemsDictionary[item] == false)
                return;

            visibleItemsDictionary[item] = false;

            ItemVisibilityChanged?.Invoke(item, false);
        }

        public void OpenItem(Item item)
        {
            // Пропускаем если предмет уже был открыт
            if (openedItemsDictionary[item])
                return;

            openedItemsDictionary[item] = true;

            OnItemOpenedCallback?.Invoke(item);
        }

        public Tuple<Inventory, Item> FindTool(CreatureCmp creature, ToolType toolType)
        {
            int creatureRoomId = creature.Movement.CurrentTile.Room.Id;

            // Сначала ищем на складе
            StorageBuildingCmp storage = StorageManager.GetStorageWithToolItem(creature, toolType);
            if (storage != null)
            {
                Item item = storage.GetAvailableToolItem(creature, toolType);
                return Tuple.Create(storage.Inventory, item);
            }

            if (TilesThatHaveItems[creatureRoomId].Count != 0)
            {
                // Теперь ищем на тайлах
                foreach (var item in ItemDatabase.Tools[creature.CreatureType][toolType])
                {
                    if (!TilesThatHaveItems[creatureRoomId].ContainsKey(item))
                        continue;

                    if (TilesThatHaveItems[creatureRoomId][item].Count == 0)
                        continue;

                    Inventory inventory = TilesThatHaveItems[creatureRoomId][item][0];

                    return Tuple.Create(inventory, item);
                }
            }

            return null;
        }

        public bool IsCraftingRecipeOpened(CraftingRecipe craftingRecipe)
        {
            if (openedCraftingRecipes.ContainsKey(craftingRecipe) == false)
                openedCraftingRecipes.Add(craftingRecipe, false);

            if (openedCraftingRecipes[craftingRecipe])
                return true;
            else
            {
                if (GameplayScene.Instance.ProgressTree.UnlockedItems[craftingRecipe.MainItem] == false)
                    return false;

                openedCraftingRecipes[craftingRecipe] = true;

                return true;
            }
        }

        public void GenerateWorld()
        {
            World world = GameplayScene.Instance.World;

            // Генерация животных
            for (int i = 0; i < 20; i++)
            {
                Tile randomTile = world.GetTileAt(MyRandom.Range(GameplayScene.WorldSize), MyRandom.Range(GameplayScene.WorldSize));
                if (randomTile.GroundTopType != GroundTopType.Water && randomTile.GroundTopType != GroundTopType.DeepWater)
                {
                    AnimalTemplate animalTemplate = AnimalTemplateDatabase.GetRandomWildAnimalTemplate();

                    int randomDaysUntilAging = MyRandom.Range(1, animalTemplate.DaysUntilAging);

                    GameplayScene.Instance.SpawnAnimal(randomTile.X, randomTile.Y, animalTemplate, randomDaysUntilAging);
                }
            }

            // Генерация дикого улья (10 попыток заспавнить улей)
            int maxBeeHivesCount = MyRandom.Range(1, 3);
            for (int j = 0; j < maxBeeHivesCount; j++)
            {
                for (int i = 0; i < 10; i++)
                {
                    int randomX = MyRandom.Range(GameplayScene.WorldSize);
                    int randomY = MyRandom.Range(GameplayScene.WorldSize);
                    Entity entity = TryToBuild(Engine.Instance.Buildings["wild_bee_hive"], randomX, randomY, Direction.DOWN, true);
                    if (entity != null)
                    {
                        // После генерации дикий улей будет иметь рандомный прогресс генерации меда
                        entity.Get<BeeHiveBuildingCmp>().SetProgress(MyRandom.NextFloat());
                        break;
                    }
                }
            }

            // Генерация одуванчиков вокруг ульев
            foreach(var wildBeeHive in BeeHiveBuildings)
            {
                GenerateRandomlyFlowers(wildBeeHive.RangeTiles.ToList());
            }
        }

        private void GenerateRandomlyFlowers(List<Tile> tiles)
        {
            int flowersCount = MyRandom.Range(1, 5);

            if(tiles.Count < flowersCount)
            {
                flowersCount = tiles.Count;
            }

            List<BuildingTemplate> flowersPlantTemplates = Engine.Instance.Buildings
                .Where(x => x.Value.PlantData != null && x.Value.PlantData.IsFlower)
                .Select(x => x.Value)
                .ToList();

            for (int i = 0; i < flowersCount; i++)
            {
                Tile randomTile = tiles[MyRandom.Range(tiles.Count)];
                tiles.Remove(randomTile);

                BuildingTemplate plantTemplate = flowersPlantTemplates[MyRandom.Range(flowersPlantTemplates.Count)];

                Entity entity = TryToBuild(plantTemplate, randomTile.X, randomTile.Y, Direction.DOWN, true);
                if (entity != null)
                {
                    FarmPlot wildFarmPlot = entity.Get<FarmPlot>();
                    wildFarmPlot.SetPlantParameters(MyRandom.Range(3) == 2 ? 100 : MyRandom.Range(75, 100), 0);
                    wildFarmPlot.MakeWild();
                }
            }
        }

        public void Update(Season currentSeason)
        {
            ItemsDecayer.Update(currentSeason);
            LaborManager.Update();

            for (int i = 0; i < attackInfos.Count; i++)
            {
                AttackInfo attackInfo = attackInfos[i];
                if (attackInfo.IsCompleted)
                {
                    attackInfos.Remove(attackInfo);
                    i--;
                }
                else
                    attackInfos[i].Update();
            }
        }

        public void CbOnTileWalkableChanged(Tile tile)
        {
            // Перестраиваем путь всем существам
            foreach (var entity in GameplayScene.Instance.CreatureLayer.Entities)
            {
                CreatureCmp creatureCmp = entity.Get<CreatureCmp>();
                if(creatureCmp != null && creatureCmp.IsDead == false)
                {
                    creatureCmp.Movement.RebuildPath(tile);
                }
            }

            // Добавление новых id в коллекции тайлов, строений и складов
            List<int> roomsIds = GameplayScene.Instance.World.GetRoomsIds();
            roomsIds.Add(-1);
            for (int i = 0; i < roomsIds.Count; i++)
            {
                int roomId = roomsIds[i];

                if (TilesThatHaveItems.ContainsKey(roomId) == false)
                    TilesThatHaveItems.Add(roomId, new Dictionary<Item, List<Inventory>>());

                if (BuildingsToDestruct.ContainsKey(roomId) == false)
                    BuildingsToDestruct.Add(roomId, new List<BuildingCmp>());
            }

            // Попытка распихнуть все строения id которых уже не существуют в новые коллекции
            List<int> roomIdsToRemove = new List<int>();

            GameplayScene.Instance.World.InventoryLocator.LocateAll();

            ReallocateInventories(roomsIds, roomIdsToRemove, TilesThatHaveItems);
            ReallocateBuildings(roomsIds, roomIdsToRemove, BuildingsToDestruct);

            // Попытка распихнуть строения находящиеся в roomId == -1 в действующие roomId
            for (int i = BuildingsToDestruct[-1].Count - 1; i >= 0; i--)
            {
                if(BuildingsToDestruct[-1][i].IsCanBeAchieved())
                {
                    BuildingsToDestruct[-1][i].AddBuildingToBuildingsToDestruct();
                    BuildingsToDestruct[-1].RemoveAt(i);
                }
            }
            
            // Удаление коллекций id которых не существует
            for (int i = 0; i < roomIdsToRemove.Count; i++)
            {
                int roomId = roomIdsToRemove[i];

                TilesThatHaveItems.Remove(roomId);

                BuildingsToDestruct.Remove(roomId);
            }

            Inventory pile = tile.World.TileItems.GetPile(tile);

            if(pile?.TotalItemsCount > 0)
            {
                if(tile.IsWalkable == false)
                {
                    Tile freeTile = tile.GetAllNeighbourTiles().Where(x => x.IsWalkable).FirstOrDefault();

                    if(freeTile != null)
                    {
                        pile.ThrowCargo(freeTile);
                    }
                }
            }
        }

        private void ReallocateBuildings(List<int> roomsIds, List<int> roomsToRemove, Dictionary<int, List<BuildingCmp>> collection)
        {
            foreach (var kvp in collection)
            {
                int roomId = kvp.Key;
                List<BuildingCmp> buildings = kvp.Value;

                if(roomsIds.Contains(roomId) == false)
                {
                    if(roomsToRemove.Contains(roomId) == false)
                        roomsToRemove.Add(roomId);

                    foreach(var building in buildings)
                    {
                        building.AddBuildingToBuildingsToDestruct();
                    }
                }
            }
        }

        private void ReallocateInventories(List<int> roomsIds, List<int> roomIdsToRemove, 
            Dictionary<int, Dictionary<Item, List<Inventory>>> collection)
        {
            foreach (var kvp in collection)
            {
                int roomId = kvp.Key;
                Dictionary<Item, List<Inventory>> itemStoragePair = kvp.Value;

                if (roomsIds.Contains(roomId) == false)
                {
                    if(roomIdsToRemove.Contains(roomId) == false)
                        roomIdsToRemove.Add(roomId);

                    foreach (var kvp2 in itemStoragePair)
                    {
                        foreach (var inventory in kvp2.Value)
                        {
                            int inventoryRoomId = inventory.GetRoom() == null ? -1 : inventory.GetRoom().Id;
                            
                            if (collection[inventoryRoomId].ContainsKey(kvp2.Key) == false)
                                collection[inventoryRoomId].Add(kvp2.Key, new List<Inventory>());

                            collection[inventoryRoomId][kvp2.Key].Add(inventory);
                        }
                    }
                }
            }

        }

        public void AddAttackInfo(AttackInfo attackInfo)
        {
            attackInfos.Add(attackInfo);
        }

        public void Render()
        {
            for(int i = 0; i < attackInfos.Count; i++)
            {
                attackInfos[i].Render();
            }
        }

        public Entity TryToBuild(BuildingTemplate buildingTemplate, int x, int y, Direction buildingDirection, bool completeImmediately = false)
        {
            return TryToPlace(buildingTemplate, x, y, buildingDirection, GameplayScene.BuildingsRequiredBuilding ? completeImmediately : true);
        }

        // Unlike TryToBuild, ignores the instant_build debug option, e.g. when restoring a save.
        public Entity TryToPlace(BuildingTemplate buildingTemplate, int x, int y, Direction buildingDirection, bool isCompleted)
        {
            var localGroundPatternMatrix = Utils.RotateMatrix(buildingTemplate.GroundPattern, buildingDirection);

            Tile[,] tiles = new Tile[localGroundPatternMatrix.GetLength(0), localGroundPatternMatrix.GetLength(1)];

            bool isValid = true;

            int columns = localGroundPatternMatrix.GetLength(0);
            int rows = localGroundPatternMatrix.GetLength(1);

            for (int i = x; i < x + columns; i++)
            {
                for (int j = y; j < y + rows; j++)
                {
                    Tile checkTile = GameplayScene.Instance.World.GetTileAt(i, j);
                    isValid = buildingManager.CheckTileByGroundPattern(buildingTemplate, localGroundPatternMatrix, 
                        GameplayScene.Instance.World.GetTileAt(x, y), checkTile, isCompleted == false);
                    if(isValid)
                    {
                        tiles[i - x, j - y] = checkTile;
                    }
                    else
                    {
                        break;
                    }
                }

                if (isValid == false)
                    return null;
            }

            Entity entity = buildingTemplate.CreateEntity(tiles, buildingDirection, isCompleted, 0);

            if (entity == null)
                return null;

            GameplayScene.Instance.AddEntity(entity);

            return entity;
        }

        public WorldManagerSaveData GetSaveData()
        {
            WorldManagerSaveData saveData = new WorldManagerSaveData();
            saveData.OpenedItems = new List<int>();
            foreach (var kvp in openedItemsDictionary)
            {
                Item item = kvp.Key;
                bool isOpened = kvp.Value;

                if(isOpened == false)
                {
                    continue;
                }

                saveData.OpenedItems.Add(item.Id);
            }

            saveData.HiddenItems = new List<int>();
            foreach(var kvp in visibleItemsDictionary)
            {
                Item item = kvp.Key;
                bool isVisible = kvp.Value;

                if(isVisible)
                {
                    continue;
                }

                saveData.HiddenItems.Add(item.Id);
            }

            saveData.NewSettlersFoodRationFilters = new Dictionary<int, bool>();
            foreach(var kvp in NewSettlerFoodRationFilters)
            {
                saveData.NewSettlersFoodRationFilters.Add(kvp.Key.Id, kvp.Value);
            }

            return saveData;
        }

    }
}
