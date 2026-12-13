using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Media;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Penumbra;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Technolithic
{
    public enum BackgroundSongState
    {
        Pause,
        Play
    }

    public class GameplayScene : Scene
    {
        public static GameplayScene Instance { get; private set; }

        public static int WorldSize { get; private set; }
        public static string WorldName { get; private set; }

        public static Tile MouseTile { get; private set; }
        public static Vector2 MouseTilePosition { get; private set; }
        public static Vector2 MouseWorldPosition { get; private set; }

        private static UIRootNode uiRootNode;
        public static UIRootNodeScript UIRootNodeScript { get; private set; }

        public static bool MouseOnUI { get; set; } = false;
        public static bool OnGameMenu { get; set; } = false;

        public AchievementManager AchievementManager { get; private set; }
        public ResourcesLimitManager ResourcesLimitManager { get; private set; }
        public TotalResourcesChart TotalResourcesChart { get; private set; }
        public ProblemIndicatorManager ProblemIndicatorManager { get; private set; }
        public NomadsManager NomadsManager { get; private set; }
        public AnimalSpawnManager AnimalSpawnManager { get; private set; }
        public ProgressTree ProgressTree { get; private set; }
        public TradingSystem TradingSystem { get; private set; }
        public MMessageManager MessageManager { get; private set; }
        public WaterChunkManager WaterChunkManager { get; private set; }
        public PrecipitationManager PrecipitationManager { get; private set; }
        public EnergyManager EnergyManager { get; private set; }
        public SmokeManager SmokeManager { get; private set; }
        public WeatherSoundManager WeatherSoundManager { get; private set; }
        public BuildingRangeRenderer BuildingRangeRenderer { get; private set; }
        private CreatureNameRenderer creatureNameRenderer;

        public WorldState WorldState { get; private set; }

        public static WorldManager WorldManager { get; private set; }

        public static PlayerTools PlayerTools { get; private set; }

        public static PlayerCommandQueue Commands { get; private set; }

        public static SimulationClock Clock { get; private set; }

        public static EntityIds Entities { get; private set; }

        public World World { get; private set; } 

        private Layer entityLayer;
        public Layer CreatureLayer { get; private set; }

        public PenumbraComponent Penumbra { get; private set; }

        public static bool BuildingsRequiredDestructing { get; set; } = true;
        public static bool BuildingsRequiredBuilding { get; set; } = true;
        public static bool ShowWaterChunks { get; set; } = false;

        public GameplayCamera GameplayCamera { get; private set; }

        public StormManager StormManager { get; private set; }

        public bool IsAutosaveTriggered { get; set; } = false;

        private List<Song> backgroundSongs;
        private int backgroundSongIndex = 0;
        private BackgroundSongState backgroundSongState = BackgroundSongState.Play;
        private float backgroundSongPauseTimer = 0;
        private int pauseBetweenBackgroundSongs = 600;

        // *** Save system independent ***
        public GameOverlayManager OverlayManager { get; private set; }

        private RenderTarget2D _overlayRenderTarget;

        private Effect _overlayGrayscaleEffect;

        public GameplayScene(string saveFileName, int worldSize, string worldName)
        {
            MediaPlayer.Stop();
            MediaPlayer.IsMuted = false;

            backgroundSongs = new List<Song>
            {
                ResourceManager.GetSong("music_1"),
                ResourceManager.GetSong("music_2")
            };

            backgroundSongIndex = MyRandom.Range(0, backgroundSongs.Count);

            MediaPlayer.Play(backgroundSongs[backgroundSongIndex]);

            WorldName = worldName;

            if (string.IsNullOrEmpty(saveFileName))
            {
                WorldSize = worldSize;
            }
            else
            {
                SaveManager saveManager = new StorageSaveManager(Path.Combine("Saves", worldName), saveFileName);
                saveManager.Load();
                WorldSize = saveManager.Data.WorldSize;
                if (WorldSize == 0)
                {
                    WorldSize = 128;
                }
            }

            MouseOnUI = false;
            OnGameMenu = false;

            Instance = this;

            entityLayer = CreateLayer("Entity");
            entityLayer.Entities.SortByYAxisWhenAdded = true;
            CreatureLayer = CreateLayer("Creature");
            CreatureLayer.Entities.SortByYAxisAlways = true;

            Penumbra = new PenumbraComponent(Engine.Instance);
            Penumbra.Initialize();

            GameplayCamera = new GameplayCamera(false);

            Entities = new EntityIds();
            Commands = new PlayerCommandQueue();
            Clock = new SimulationClock();
            PlayerTools = new PlayerTools();

            if (string.IsNullOrEmpty(saveFileName))
            {
                WorldManager = new WorldManager(null);

                AchievementManager = new AchievementManager(null);
                TotalResourcesChart = new TotalResourcesChart();
                ResourcesLimitManager = new ResourcesLimitManager(null);
                ProblemIndicatorManager = new ProblemIndicatorManager();
                CreateWorld(null);
                WorldState = new WorldState(null, Engine.Instance.WindSettings);
                WeatherSoundManager = new WeatherSoundManager(WorldState);
                NomadsManager = new NomadsManager(null);
                AnimalSpawnManager = new AnimalSpawnManager();
                TradingSystem = new TradingSystem();
                ProgressTree = new ProgressTree(null);

                WorldGenerator worldGenerator = new WorldGenerator(World, WorldManager);

                WorldManager.GenerateWorld();

                WaterChunkManager = new WaterChunkManager();
                EnergyManager = new EnergyManager();
                PrecipitationManager = new PrecipitationManager(WorldState.CurrentSeason);

                // Initializing water chunk manager
                Dictionary<MChunk, WaterChunk> chunkWaterChunkKvp = new Dictionary<MChunk, WaterChunk>();
                List<WaterChunk> waterChunks = new List<WaterChunk>();

                for (int x = 0; x < World.Width; x++)
                {
                    for (int y = 0; y < World.Height; y++)
                    {
                        Tile tile = World.GetTileAt(x, y);

                        if (tile.GroundTopType == GroundTopType.Water || tile.GroundTopType == GroundTopType.DeepWater)
                        {
                            if (chunkWaterChunkKvp.ContainsKey(tile.Chunk) == false)
                            {
                                Color color = ((tile.Chunk.Y * (World.Width / MChunk.CHUNK_SIZE) + tile.Chunk.X) + tile.Chunk.Y % 2) % 2 == 1 ? Color.Yellow : Color.Orange;
                                WaterChunk waterChunk = new WaterChunk();
                                waterChunk.Color = color * 0.25f;
                                waterChunks.Add(waterChunk);
                                chunkWaterChunkKvp.Add(tile.Chunk, waterChunk);
                            }

                            chunkWaterChunkKvp[tile.Chunk].AddTile(tile);
                        }
                    }
                }

                // Удаление чанков, которые не соответствуют требованиям, иначе привязываем к тайлам
                for (int i = waterChunks.Count - 1; i >= 0; i--)
                {
                    if (waterChunks[i].IsUnrequired)
                    {
                        waterChunks.RemoveAt(i);
                    }
                    else
                    {
                        WaterChunkManager.AddWaterChunk(waterChunks[i]);
                        waterChunks[i].Initialize(-1);
                    }
                }

                SpawnSettler(80, 50, SettlerGenerator.GenerateSettler());
                SpawnSettler(81, 50, SettlerGenerator.GenerateSettler());
                SpawnSettler(80, 51, SettlerGenerator.GenerateSettler());
                SpawnSettler(81, 51, SettlerGenerator.GenerateSettler());
                SpawnSettler(82, 50, SettlerGenerator.GenerateSettler());

                RenderManager.MainCamera.Position = new Vector2(80 * Engine.TILE_SIZE, 51 * Engine.TILE_SIZE);
                RenderManager.MainCamera.Zoom = 2.0f;
            }
            else
            {
                SaveManager saveManager = new StorageSaveManager(Path.Combine("Saves", worldName), saveFileName);
                saveManager.Load();

                OldSaveConverter.Convert(saveManager);
                Entities.ContinueFrom(saveManager.Data.NextEntityId);

                WorldManager = new WorldManager(saveManager.Data.WorldManagerSaveData);

                AchievementManager = new AchievementManager(saveManager.Data.UnlockedAchievements);
                TotalResourcesChart = new TotalResourcesChart();
                ResourcesLimitManager = new ResourcesLimitManager(saveManager.Data.ResourcesLimits);
                ProblemIndicatorManager = new ProblemIndicatorManager();

                CreateWorld(saveManager.Data.WorldSaveData);
                WorldState = new WorldState(saveManager.Data.WorldStateSaveData, Engine.Instance.WindSettings);
                WeatherSoundManager = new WeatherSoundManager(WorldState);
                NomadsManager = new NomadsManager(saveManager.Data.NomadsManagerSaveData);
                AnimalSpawnManager = new AnimalSpawnManager();
                TradingSystem = new TradingSystem();
                ProgressTree = new ProgressTree(saveManager.Data.ProgressTreeSaveData);
                WaterChunkManager = new WaterChunkManager();
                EnergyManager = new EnergyManager();
                PrecipitationManager = new PrecipitationManager(WorldState.CurrentSeason);

                if (saveManager.Data.IrrigationCanalsToCheck != null)
                {
                    foreach (var point in saveManager.Data.IrrigationCanalsToCheck)
                    {
                        irrigationCanalsToCheck.Add(World.GetTileAt(point.X, point.Y));
                    }
                }

                foreach (var waterChunkSaveData in saveManager.Data.WaterChunkSaveDatas)
                {
                    WaterChunk waterChunk = new WaterChunk();
                    WaterChunkManager.AddWaterChunk(waterChunk);

                    foreach (var point in waterChunkSaveData.Tiles)
                    {
                        Tile tile = World.GetTileAt(point.Item1, point.Item2);
                        Color color = ((tile.Chunk.Y * (World.Width / MChunk.CHUNK_SIZE) + tile.Chunk.X) + tile.Chunk.Y % 2) % 2 == 1 ? Color.Yellow : Color.Orange;
                        waterChunk.Color = color * 0.25f;
                        waterChunk.AddTile(tile);
                    }

                    waterChunk.Initialize(waterChunkSaveData.CurrentFishCount);
                }

                Dictionary<HutBuildingCmp, List<int>> hutAssignedCreaturesPairs = new Dictionary<HutBuildingCmp, List<int>>();

                foreach (var buildingSaveData in saveManager.Data.BuildingSaveDatas)
                {
                    string buildingTemplateName = buildingSaveData.BuildingTemplateName;

                    if(Engine.Instance.Buildings.ContainsKey(buildingTemplateName) == false)
                    {
                        continue;
                    }

                    BuildingTemplate buildingTemplateToCheck = Engine.Instance.Buildings[buildingTemplateName];

                    Tile[,] tiles = new Tile[buildingSaveData.Tiles.GetLength(0), buildingSaveData.Tiles.GetLength(1)];

                    for (int x = 0; x < tiles.GetLength(0); x++)
                    {
                        for (int y = 0; y < tiles.GetLength(1); y++)
                        {
                            tiles[x, y] = World.GetTileAt(buildingSaveData.Tiles[x, y]);
                        }
                    }

                    Entity buildingEntity = WorldManager.TryToPlace(buildingTemplateToCheck, tiles[0, 0].X, tiles[0, 0].Y,
                        buildingSaveData.Direction, buildingSaveData.IsBuilt);

                    if(buildingEntity == null)
                    {
                        continue;
                    }

                    RestoreEntityId(buildingEntity, buildingSaveData.EntityId);

                    ConstructionSiteCmp constructionSite = buildingEntity.GetConstructionSite();
                    if (constructionSite != null)
                    {
                        constructionSite.ConstructionProgress = buildingSaveData.BuildingProgress;

                        LoadInventoryItems(constructionSite.Inventory, buildingSaveData.InventoryItems);

                        continue;
                    }

                    BuildingCmp buildingCmp = buildingEntity.Get<BuildingCmp>();

                    buildingCmp.DeconstructionProgress = buildingSaveData.DestructingProgress;

                    if (buildingCmp.BuildingTemplate.FuelConsumer != null)
                    {
                        if (buildingSaveData.ConsumableFuel != null)
                        {
                            buildingCmp.CurrentFuelCondition = buildingSaveData.CurrentFuelCondition;

                            foreach (var kvp in buildingSaveData.ConsumableFuel)
                            {
                                if (ItemDatabase.GetItemById(kvp.Key) != null)
                                {
                                    buildingCmp.SetFuelFilter(ItemDatabase.GetItemById(kvp.Key), kvp.Value);
                                }
                            }
                        }
                    }

                    switch (buildingCmp.BuildingTemplate.BuildingType)
                    {
                        case BuildingType.FarmPlot:
                            {
                                FarmPlot farmPlot = buildingCmp as FarmPlot;
                                farmPlot.SetPlantParameters(
                                        buildingSaveData.GrowthPercent,
                                        buildingSaveData.AdditionalHarvestScrore);

                                if (buildingSaveData.IsWild)
                                {
                                    farmPlot.MakeWild();
                                }

                                farmPlot.Harvest = buildingSaveData.Harvest;
                                farmPlot.Chop = buildingSaveData.Chop;
                                farmPlot.Fertilize = buildingSaveData.Fertilize;
                                farmPlot.Irrigate = buildingSaveData.Irrigate;
                                farmPlot.DestructingCurrentProgress = buildingSaveData.HarvestingCurrentProgress;
                            }
                            break;
                        case BuildingType.Gate:
                            {
                                GateCmp gateCmp = buildingCmp as GateCmp;
                                gateCmp.SetState(buildingSaveData.GateState);
                            }
                            break;
                        case BuildingType.Stockpile:
                            {
                                StorageBuildingCmp storageBuildingCmp = buildingCmp as StorageBuildingCmp;

                                foreach (var filterKVP in buildingSaveData.StorageFilters)
                                {
                                    if (ItemDatabase.GetItemById(filterKVP.Key) == null)
                                        continue;

                                    storageBuildingCmp.SetItemFilter(ItemDatabase.GetItemById(filterKVP.Key), filterKVP.Value);
                                }

                                storageBuildingCmp.SetAllowanceMode(buildingSaveData.AllowanceMode);
                                storageBuildingCmp.CurrentCapacity = buildingSaveData.StorageCapacity;
                                storageBuildingCmp.SetPriority(buildingSaveData.StoragePriority);
                            }
                            break;
                        case BuildingType.Crafter:
                            {
                                CrafterBuildingCmp crafterBuildingCmp = buildingCmp as CrafterBuildingCmp;

                                crafterBuildingCmp.CurrentCraftingProgress = buildingSaveData.CurrentCraftingProgress;
                                crafterBuildingCmp.IsPrepared = buildingSaveData.IsCrafterPrepared;

                                foreach (var kvp in buildingSaveData.CraftingRecipesToCraft)
                                {
                                    if (!crafterBuildingCmp.Crafter.IdCraftingRecipePair.ContainsKey(kvp.Key))
                                        continue;

                                    CraftingRecipe craftingRecipe = crafterBuildingCmp.Crafter.IdCraftingRecipePair[kvp.Key];

                                    if (kvp.Value == 100)
                                    {
                                        crafterBuildingCmp.RepeatCraftingRecipe(craftingRecipe);
                                    }
                                    else if (kvp.Value > 0)
                                    {
                                        crafterBuildingCmp.SetCraftingRecipe(craftingRecipe, kvp.Value);
                                    }
                                }
                            }
                            break;
                        case BuildingType.FishTrap:
                            {
                                FishTrap fishTrap = buildingCmp as FishTrap;

                                fishTrap.CatchedItem = ItemDatabase.GetItemById(buildingSaveData.FishTrapCatchedItemId);
                                fishTrap.CurrentTime = buildingSaveData.FishTrapCurrentTime;
                                fishTrap.CurrentNumberOfUses = buildingSaveData.FishTrapCurrentNumberOfUses;
                            }
                            break;
                        case BuildingType.Deposit:
                            {
                                DepositCmp depositCmp = buildingCmp as DepositCmp;

                                depositCmp.IsMarkedToObtain = buildingSaveData.IsMarkedToObtain;
                                depositCmp.MiningCurrentTime = buildingSaveData.MiningCurrentTime;
                                depositCmp.CurrentStage = buildingSaveData.DepositCurrentStage;
                            }
                            break;
                        case BuildingType.AnimalPen:
                            {
                                AnimalPenBuildingCmp animalPenBuilding = buildingCmp as AnimalPenBuildingCmp;

                                animalPenBuilding.IsFlaggedToCleanManure = buildingSaveData.IsFlaggedToCleanManure;

                                animalPenBuilding.CurrentManureProgress = buildingSaveData.CurrentManureProgress;

                                if (buildingSaveData.AnimalsFilters != null)
                                {
                                    foreach (var kvp in buildingSaveData.AnimalsFilters)
                                    {
                                        AnimalTemplate animalTemplate = AnimalTemplateDatabase.GetAnimalTemplateByName(kvp.Key);
                                        bool flag = kvp.Value;
                                        animalPenBuilding.SetAnimalFilter(animalTemplate, flag);
                                    }
                                }
                            }
                            break;
                        case BuildingType.BeeHive:
                            {
                                BeeHiveBuildingCmp beeHiveBuildingCmp = buildingCmp as BeeHiveBuildingCmp;
                                beeHiveBuildingCmp.SetSaveData(buildingSaveData);
                            }
                            break;
                        case BuildingType.Mine:
                            {
                                MineBuildingCmp mineBuildingCmp = buildingCmp as MineBuildingCmp;
                                mineBuildingCmp.Timer = buildingSaveData.MineBuildingTimer;
                                mineBuildingCmp.AutoMineSpawnedDeposits = buildingSaveData.MineBuildingAutoMineSpawnedDeposits;
                            }
                            break;
                        case BuildingType.TradingPost:
                            {
                                TradingPostBuildingCmp tradingPost = buildingCmp as TradingPostBuildingCmp;
                                Dictionary<ITradable, int> goods = new Dictionary<ITradable, int>();

                                foreach(var kvp in buildingSaveData.TradingPostAnimals)
                                {
                                    AnimalTemplate animalTemplate = AnimalTemplateDatabase.GetAnimalTemplateByName(kvp.Key);
                                    if(animalTemplate != null)
                                    {
                                        goods.Add(animalTemplate, kvp.Value);
                                    }
                                }

                                foreach(var kvp in buildingSaveData.TradingPostItems)
                                {
                                    Item item = ItemDatabase.GetItemById(kvp.Key);
                                    if (item != null)
                                    {
                                        goods.Add(item, kvp.Value);
                                    }
                                }

                                tradingPost.SetAssortment(goods);
                            }
                            break;
                        case BuildingType.Hut:
                            {
                                HutBuildingCmp hut = buildingCmp as HutBuildingCmp;
                                hutAssignedCreaturesPairs.Add(hut, buildingSaveData.HutAssignedCreatureIds ?? new List<int>());
                            }
                            break;
                    }

                    LoadInventoryItems(buildingCmp.Inventory, buildingSaveData.InventoryItems);

                    buildingCmp.Destruct = buildingSaveData.Destruct;
                }

                // By the ids in the save, which link pets to owners and settlers to huts
                Dictionary<int, CreatureCmp> creaturesById = new Dictionary<int, CreatureCmp>();

                Dictionary<int, int> parentChildBinding = new Dictionary<int, int>();

                foreach (var creatureSaveData in saveManager.Data.CreatureSaveDatas)
                {
                    switch (creatureSaveData.CreatureType)
                    {
                        case CreatureType.Settler:
                            {
                                SettlerInfo settlerInfo = new SettlerInfo(creatureSaveData.Name,
                                    creatureSaveData.HairColor, creatureSaveData.BodyTextureId, creatureSaveData.HairTextureId);

                                Settler settlerEntity = SpawnSettler(creatureSaveData.X, creatureSaveData.Y, settlerInfo);
                                SettlerCmp settlerCmp = settlerEntity.Get<SettlerCmp>();
                                RestoreEntityId(settlerEntity, creatureSaveData.EntityId);

                                creaturesById[creatureSaveData.EntityId] = settlerCmp;

                                if(creatureSaveData.ChildEntityId != 0)
                                {
                                    parentChildBinding[creatureSaveData.EntityId] = creatureSaveData.ChildEntityId;
                                }

                                foreach (var foodItem in Engine.Instance.SettlerRation)
                                {
                                    bool allowed = true;

                                    if(creatureSaveData.Ration.ContainsKey(foodItem.Id))
                                    {
                                        allowed = creatureSaveData.Ration[foodItem.Id];
                                    }

                                    settlerCmp.FoodRation.SetFilter(foodItem, allowed);
                                }

                                if(creatureSaveData.Tools != null)
                                {
                                    foreach(var tpl in creatureSaveData.Tools)
                                    {
                                        int itemId = tpl.Item1;
                                        int itemAmount = tpl.Item2;
                                        float itemDurability = tpl.Item3;

                                        Item item = ItemDatabase.GetItemById(itemId);

                                        ItemContainer itemContainer = new ItemContainer(item, itemAmount, itemDurability);

                                        settlerCmp.CreatureEquipment.EquipTool(itemContainer);
                                    }
                                }

                                if (creatureSaveData.OutfitId != -1)
                                {
                                    settlerCmp.CreatureEquipment.ClothingItemContainer = new ItemContainer(
                                        ItemDatabase.GetItemById(creatureSaveData.OutfitId),
                                        creatureSaveData.OutfitFactWeight,
                                        creatureSaveData.OutfitDurability);
                                }

                                if (creatureSaveData.TopOutfitId != -1)
                                {
                                    settlerCmp.CreatureEquipment.TopClothingItemContainer = new ItemContainer(
                                        ItemDatabase.GetItemById(creatureSaveData.TopOutfitId),
                                        creatureSaveData.TopOutfitFactWeight,
                                        creatureSaveData.TopOutfitDurability);
                                }

                                foreach (var kvp in creatureSaveData.LaborTypePriorityPair.OrEmptyIfNull())
                                {
                                    settlerCmp.SetLaborPriority(kvp.Key, kvp.Value);
                                }

                                settlerCmp.CreatureStats.Hunger.CurrentValue = creatureSaveData.Hunger;
                                settlerCmp.CreatureStats.Health.CurrentValue = creatureSaveData.Health;
                                settlerCmp.CreatureStats.Energy.CurrentValue = creatureSaveData.Energy;
                                settlerCmp.CreatureStats.Temperature.CurrentValue = creatureSaveData.Temperature;
                                settlerCmp.CreatureStats.Happiness.CurrentValue = creatureSaveData.Happiness;

                                // TODO: Костыль, т.к. при загрузке старых сохранений у всех существ настроение будет равно 0 и они сразу уйдут с поселения
                                if(settlerCmp.CreatureStats.Happiness.CurrentValue <= 0)
                                {
                                    settlerCmp.CreatureStats.Happiness.CurrentValue = settlerCmp.CreatureStats.Happiness.MaxValue;
                                }

                                Tile tile = World.GetTileAt(creatureSaveData.X, creatureSaveData.Y);

                                // TODO: костыль (в идеале поселенец должен знать куда положить эти предметы)
                                foreach (var inventoryItem in creatureSaveData.InventoryItems)
                                {
                                    if (inventoryItem.Item2 != 0)
                                    {
                                        if (ItemDatabase.GetItemById(inventoryItem.Item1) != null)
                                        {
                                            World.TileItems.Drop(tile, new ItemContainer(ItemDatabase.GetItemById(inventoryItem.Item1),
                                                inventoryItem.Item2, inventoryItem.Item3));
                                        }
                                    }
                                }

                                if (creatureSaveData.StatusEffects != null)
                                {
                                    foreach (var kvp in creatureSaveData.StatusEffects)
                                    {
                                        StatusEffectId statusEffectId = kvp.Key;
                                        float statusEffectProgress = kvp.Value;
                                        StatusEffect statusEffect = settlerCmp.StatusEffectsManager.AddStatusEffect(kvp.Key);
                                        statusEffect.ResetProgress(statusEffectProgress);
                                    }
                                }
                            }
                            break;
                        case CreatureType.Animal:
                            {
                                AnimalTemplate animalTemplate = AnimalTemplateDatabase.GetAnimalTemplateByName(creatureSaveData.AnimalTemplateName);
                                AnimalCmp animalCmp = SpawnAnimal(creatureSaveData.X, creatureSaveData.Y, animalTemplate, creatureSaveData.DaysUntilAging);
                                if (creatureSaveData.HasCustomName == true)
                                {
                                    animalCmp.Rename(creatureSaveData.Name);
                                }
                                RestoreEntityId(animalCmp.Entity, creatureSaveData.EntityId);

                                creaturesById[creatureSaveData.EntityId] = animalCmp;

                                if (creatureSaveData.ChildEntityId != 0)
                                {
                                    parentChildBinding[creatureSaveData.EntityId] = creatureSaveData.ChildEntityId;
                                }

                                animalCmp.CreatureStats.Hunger.CurrentValue = creatureSaveData.Hunger;
                                animalCmp.CreatureStats.Health.CurrentValue = creatureSaveData.Health;
                                animalCmp.CreatureStats.Energy.CurrentValue = creatureSaveData.Energy;
                                animalCmp.CreatureStats.Temperature.CurrentValue = creatureSaveData.Temperature;
                                animalCmp.CreatureStats.Happiness.CurrentValue = creatureSaveData.Happiness;

                                // TODO: Костыль, т.к. при загрузке старых сохранений у всех существ настроение будет равно 0 и они сразу уйдут с поселения
                                if (animalCmp.CreatureStats.Happiness.CurrentValue <= 0)
                                {
                                    animalCmp.CreatureStats.Happiness.CurrentValue = animalCmp.CreatureStats.Happiness.MaxValue;
                                }

                                Tile tile = World.GetTileAt(creatureSaveData.X, creatureSaveData.Y);

                                // TODO: костыль (в идеале поселенец должен знать куда положить эти предметы)
                                foreach (var inventoryItem in creatureSaveData.InventoryItems)
                                {
                                    if (inventoryItem.Item2 != 0)
                                    {
                                        World.TileItems.Drop(tile, new ItemContainer(ItemDatabase.GetItemById(inventoryItem.Item1),
                                        inventoryItem.Item2, inventoryItem.Item3));
                                    }
                                }

                                foreach (var kvp in creatureSaveData.LaborTypePriorityPair.OrEmptyIfNull())
                                {
                                    animalCmp.SetLaborPriority(kvp.Key, kvp.Value);
                                }

                                if (creatureSaveData.Tools != null)
                                {
                                    foreach (var tpl in creatureSaveData.Tools)
                                    {
                                        int itemId = tpl.Item1;
                                        int itemAmount = tpl.Item2;
                                        float itemDurability = tpl.Item3;

                                        Item item = ItemDatabase.GetItemById(itemId);

                                        ItemContainer itemContainer = new ItemContainer(item, itemAmount, itemDurability);

                                        animalCmp.CreatureEquipment.EquipTool(itemContainer);
                                    }
                                }

                                if (creatureSaveData.OutfitId != -1)
                                {
                                    animalCmp.CreatureEquipment.ClothingItemContainer = new ItemContainer(
                                        ItemDatabase.GetItemById(creatureSaveData.OutfitId),
                                        creatureSaveData.OutfitFactWeight,
                                        creatureSaveData.OutfitDurability);
                                }

                                if (creatureSaveData.TopOutfitId != -1)
                                {
                                    animalCmp.CreatureEquipment.TopClothingItemContainer = new ItemContainer(
                                        ItemDatabase.GetItemById(creatureSaveData.TopOutfitId),
                                        creatureSaveData.TopOutfitFactWeight,
                                        creatureSaveData.TopOutfitDurability);
                                }

                                animalCmp.WasAttacked = creatureSaveData.WasAttacked;

                                animalCmp.ProductReadyPercent = creatureSaveData.ProductReadyPercent;

                                animalCmp.IsPregnant = creatureSaveData.IsPregnant;
                                animalCmp.PregnancyProgressInDays = creatureSaveData.PregnancyProgressInDays;

                                animalCmp.HoursPassedFromLastFertilization = creatureSaveData.HoursPassedFromLastFertilization;
                                animalCmp.NextFertilizationHoursSum = creatureSaveData.NextFertilizationHoursSum;
                                animalCmp.IsReadyToFertilization = creatureSaveData.IsReadyToFertilization;

                                animalCmp.Hunt = creatureSaveData.Hunt;
                                animalCmp.Domesticate = creatureSaveData.Domesticate;
                                animalCmp.Slaughter = creatureSaveData.Slaughter;
                                animalCmp.GatherProduct = creatureSaveData.GatherProduct;

                                if (creatureSaveData.StatusEffects != null)
                                {
                                    foreach (var kvp in creatureSaveData.StatusEffects)
                                    {
                                        StatusEffectId statusEffectId = kvp.Key;
                                        float statusEffectProgress = kvp.Value;
                                        StatusEffect statusEffect = animalCmp.StatusEffectsManager.AddStatusEffect(kvp.Key);
                                        statusEffect.ResetProgress(statusEffectProgress);
                                    }
                                }
                            }
                            break;
                    }

                }

                int tilemapHalf = (WorldSize * Engine.TILE_SIZE) / 2;
                RenderManager.MainCamera.Position = new Vector2(tilemapHalf, tilemapHalf);

                foreach(var kvp in parentChildBinding)
                {
                    if (creaturesById.TryGetValue(kvp.Key, out CreatureCmp parentCreature) == false
                        || creaturesById.TryGetValue(kvp.Value, out CreatureCmp childCreature) == false)
                    {
                        continue;
                    }

                    childCreature.Parent = parentCreature;
                    parentCreature.Child = childCreature;
                }


                foreach (var kvp in hutAssignedCreaturesPairs)
                {
                    HutBuildingCmp hut = kvp.Key;
                    List<int> assignedCreaturesIds = kvp.Value;
                    
                    int slotIndex = 0;
                    foreach (var creatureId in assignedCreaturesIds)
                    {
                        if (creatureId != 0 && creaturesById.TryGetValue(creatureId, out CreatureCmp creature))
                        {
                            hut.AssignCreature(creature, slotIndex);
                        }

                        slotIndex++;
                    }
                }
            }

            World.SetWeatherConditions(WorldState.WeatherConditions);
            WorldState.WeatherConditionsChanged += World.SetWeatherConditions;

            WorldState.OnNextDayStartedCallback += PrecipitationManager.OnDayChanged;

            NomadsManager.Begin();
            WorldState.NextHourStarted += NomadsManager.NextHour;

            AnimalSpawnManager.Begin();
            WorldState.NextHourStarted += AnimalSpawnManager.NextHour;

            // Если на карте нет ни одного улья, то раз в день, с 5-ти процентным шансом, на карте может заспавниться дикий улей
            WorldState.OnNextDayStartedCallback += SpawnBeeHivesIfThereIsNo;

            TradingSystem.Begin();

            GameplayCamera.Awake();
            GameplayCamera.Begin();

            UpdateLists();

            WeatherSoundManager.Begin();

            StormManager = new StormManager();
            SmokeManager = new SmokeManager(WorldState.Wind, Engine.Instance.WindSettings.SmokeDrift);
            MessageManager = new MMessageManager();
            BuildingRangeRenderer = new BuildingRangeRenderer();
            creatureNameRenderer = new CreatureNameRenderer(CreatureLayer, Engine.Instance.CreatureNameSettings);

            // *** Save system independent ***
            OverlayManager = new GameOverlayManager(World);

            _overlayRenderTarget = new RenderTarget2D(Engine.Graphics.GraphicsDevice, Engine.Width, Engine.Height);

            _overlayGrayscaleEffect = Engine.Instance.Content.Load<Effect>("Effects/GrayscaleEffect");

            uiRootNode = new UIRootNode(this, OverlayManager);
            UIRootNodeScript = uiRootNode.GetComponent<UIRootNodeScript>();

            uiRootNode.Awake();
            uiRootNode.Begin();

            if(ProgressTree.AreAllTechnologiesUnlocked())
            {
                AchievementManager.UnlockAchievement(AchievementId.ENGINE_OF_PROGRESS);
            }

            ProgressTree.TechnologyUnlocked += (x) =>
            {
                if (ProgressTree.AreAllTechnologiesUnlocked())
                {
                    AchievementManager.UnlockAchievement(AchievementId.ENGINE_OF_PROGRESS);
                }
            };

            Engine.Instance.OnScreenSizeChanged += OnScreenSizeChangedCallback;
        }

        private void SpawnBeeHivesIfThereIsNo(int day, Season season)
        {
            if(WorldManager.BeeHiveBuildings.Count == 0)
            {
                // Шанс спавна улья равен 5% в день
                bool spawnBeeHive = MyRandom.ProbabilityChance(5);
            
                if(spawnBeeHive)
                {
                    for (int i = 0; i < 10; i++)
                    {
                        int randomX = MyRandom.Range(WorldSize);
                        int randomY = MyRandom.Range(WorldSize);
                        Entity entity = WorldManager.TryToBuild(Engine.Instance.Buildings["wild_bee_hive"], randomX, randomY, Direction.DOWN, true);
                        if (entity != null)
                        {
                            entity.Get<BeeHiveBuildingCmp>().SetProgress(0);

                            UIRootNodeScript.NotificationsUI.GetComponent<NotificationsUIScript>()
                                        .AddNotification($"{Localization.GetLocalizedText("a_wild_bee_hive_has_appeared_near_you")}", 
                                        NotificationLevel.INFO, entity);

                            break;
                        }
                    }
                }
            }
        }

        public override void Initialize()
        {
            Engine.ClearColor = new Color(0, 0, 0);
        }

        private readonly List<Tooltip> tileTooltips = new List<Tooltip>();
        private readonly TooltipText fishTooltipText = new TooltipText("");
        private Tooltip fishTooltip;

        // The overlay's tooltip on top, then the fish in the water, each in its own window.
        private void ShowTileTooltips(Tile tile)
        {
            tileTooltips.Clear();

            Tooltip overlayTooltip = OverlayManager.GetTileTooltip(tile);
            if (overlayTooltip != null)
                tileTooltips.Add(overlayTooltip);

            if (tile.WaterChunk != null)
            {
                fishTooltip ??= new Tooltip().Add(fishTooltipText);
                fishTooltipText.Text = $"{Localization.GetLocalizedText("number_of_fish")}: " +
                    $"{tile.WaterChunk.CurrentFishCount}/{tile.WaterChunk.MaxFishCount}";

                tileTooltips.Add(fishTooltip);
            }

            if (tileTooltips.Count > 0)
                GlobalUI.ShowTooltipStack(tileTooltips);
        }

        private List<Tile> irrigationCanalsToCheck = new List<Tile>();
        private float irrigationCanalFillTimer = 0;
        private const int IRRIGATION_CANAL_SOURCE_STRENGTH = 20;

        public void BuildIrrigationCanal(Tile tile)
        {
            tile.GroundTopType = GroundTopType.IrrigationCanalEmpty;

            foreach (var nTile in tile.GetNeighbourTiles())
            {
                if (nTile.GroundTopType == GroundTopType.Water || nTile.GroundTopType == GroundTopType.IrrigationCanalFull)
                {
                    irrigationCanalsToCheck.Add(tile);
                    break;
                }
            }
        }

        public void DestructIrrigationCanal(Tile tile)
        {
            tile.GroundTopType = GroundTopType.None;
            tile.IrrigationStrength = 0;

            if(irrigationCanalsToCheck.Contains(tile))
            {
                irrigationCanalsToCheck.Remove(tile);
            }

            foreach(var neighTile in tile.GetNeighbourTiles())
            {
                if(irrigationCanalsToCheck.Contains(neighTile) == false)
                {
                    if(neighTile.GroundTopType == GroundTopType.IrrigationCanalFull)
                    {
                        irrigationCanalsToCheck.Add(neighTile);
                    }
                }
            }
        }

        public override void Update()
        {
            if(WorldManager.TotalSettlersCount >= 15)
            {
                AchievementManager.UnlockAchievement(AchievementId.TRIBE);
            }

            if (WorldManager.TotalSettlersCount >= 30)
            {
                AchievementManager.UnlockAchievement(AchievementId.VILLAGE);
            }

            if (WorldManager.TotalSettlersCount >= 60)
            {
                AchievementManager.UnlockAchievement(AchievementId.CITY);
            }

            switch (backgroundSongState)
            {
                case BackgroundSongState.Play:
                    {
                        // Воспроизведение музыки окончено
                        if(MediaPlayer.State == MediaState.Stopped)
                        {
                            backgroundSongState = BackgroundSongState.Pause;

                            backgroundSongState = 0;
                        }
                    }
                    break;
                case BackgroundSongState.Pause:
                    {
                        backgroundSongPauseTimer += Engine.DeltaTime;

                        if(backgroundSongPauseTimer >= pauseBetweenBackgroundSongs)
                        {
                            backgroundSongState = BackgroundSongState.Play;

                            backgroundSongIndex++;

                            if(backgroundSongIndex >= backgroundSongs.Count)
                            {
                                backgroundSongIndex = 0;
                            }

                            MediaPlayer.Play(backgroundSongs[backgroundSongIndex]);
                        }
                    }
                    break;
            }

            Penumbra.Transform = RenderManager.MainCamera.Transformation;
            Penumbra.AmbientColor = WorldState.TimeOfDayColor;

            MouseOnUI = false;

            uiRootNode.Update(MInput.Mouse.X, MInput.Mouse.Y);

            if (MouseOnUI == false && MouseTile != null)
            {
                ShowTileTooltips(MouseTile);
            }

            if (!OnGameMenu)
            {
                UpdateFrame();
            }

            // Commands run also while a main panel is open: panels like rations and labor priorities give them.
            MInput.ForbidReads("simulation update");
            Commands.ExecuteAll();

            if (!OnGameMenu)
            {
                Clock.RunFrame(Engine.GameSpeed, Engine.FrameWorkMilliseconds + Engine.LastDrawMilliseconds, RunTick);
                Engine.GameDeltaTime = Clock.FrameSeconds;

                UpdateView();
            }

            MInput.AllowReads();

            Commands.RunFeedback();

            if (!OnGameMenu && IsAutosaveTriggered)
            {
                IsAutosaveTriggered = false;

                string worldSavesDirectory = Path.Combine(Engine.GetGameDirectory(), "Saves", WorldName);
                if (Directory.Exists(worldSavesDirectory) == false)
                {
                    Directory.CreateDirectory(worldSavesDirectory);
                }

                for (int i = 0; i < 1000; i++)
                {
                    if (File.Exists(Path.Combine(worldSavesDirectory, $"Auto {i}")) == false)
                    {
                        SaveGame("Auto " + i, true);
                        break;
                    }
                }
            }
        }

        // Once per frame: the player's input, tools and the view. Tools don't change the world, they queue commands.
        private void UpdateFrame()
        {
            UpdateMouseWorldPosition();
            UpdateMouseTilePosition();

            PlayerTools.Update();

            GameplayCamera.Update();

            World.UpdateVisibleChunks();
        }

        // One step of 1/60 game second; the game speed is the number of steps per frame.
        // Entities added during the last tick join before this one, so the result doesn't depend on the speed.
        // Returns false to end the frame: the autosave is made right at the tick where the day started.
        private bool RunTick()
        {
            Engine.GameDeltaTime = SimulationClock.TickSeconds;

            UpdateLists();
            UpdateSimulation();

            return IsAutosaveTriggered == false;
        }

        // Reads no input and doesn't depend on the frame.
        private void UpdateSimulation()
        {
            UpdateIrrigationCanals();

            WorldState.Update();
            WorldManager.Update(WorldState.CurrentSeason);
            EnergyManager.Update();
            WaterChunkManager.Update();

            base.Update();

            World.Update();
        }

        // Once per frame after the ticks: effects that don't change the world. They move by the game time of the frame,
        // so they speed up with the game and stand still on pause.
        private void UpdateView()
        {
            WeatherSoundManager.Update();
            ProblemIndicatorManager.Update();
            StormManager.Update(WorldState.CurrentWeather, WorldState.CurrentSeason);
            MessageManager.Update();
            BuildingRangeRenderer.Update();
            SmokeManager.Update();
            WaterChunkManager.UpdateFish();
            PrecipitationManager.Update();
        }

        private void UpdateIrrigationCanals()
        {
            irrigationCanalFillTimer += Engine.GameDeltaTime;

            if(irrigationCanalFillTimer >= 0.5f)
            {
                irrigationCanalFillTimer = 0;

                for (int i = irrigationCanalsToCheck.Count - 1; i >= 0; i--)
                {
                    Tile irrigationCanalTile = irrigationCanalsToCheck[i];

                    foreach(var neighTile in irrigationCanalTile.GetNeighbourTiles())
                    {
                        if(neighTile.GroundTopType == GroundTopType.Water)
                        {
                            irrigationCanalTile.IrrigationStrength = IRRIGATION_CANAL_SOURCE_STRENGTH;
                            break;
                        }
                        else if(neighTile.GroundTopType == GroundTopType.IrrigationCanalFull)
                        {
                            if(neighTile.IrrigationStrength > irrigationCanalTile.IrrigationStrength + 1)
                            {
                                irrigationCanalTile.IrrigationStrength = neighTile.IrrigationStrength - 1;
                            }
                        }
                    }

                    bool isOnlyGreat = true;
                    // Если канал один с большим числом, то делаем его пустым
                    foreach(var neighTile in irrigationCanalTile.GetNeighbourTiles())
                    {
                        if(neighTile.GroundTopType == GroundTopType.Water)
                        {
                            isOnlyGreat = false;
                            break;
                        }
                        else if(neighTile.IrrigationStrength >= irrigationCanalTile.IrrigationStrength)
                        {
                            isOnlyGreat = false;
                            break;
                        }
                    }

                    if(isOnlyGreat)
                    {
                        irrigationCanalTile.IrrigationStrength = 0;
                    }

                    if(irrigationCanalTile.IrrigationStrength > 0)
                    {
                        irrigationCanalTile.GroundTopType = GroundTopType.IrrigationCanalFull;

                        foreach (var neighTile in irrigationCanalTile.GetNeighbourTiles())
                        {
                            if (neighTile.GroundTopType == GroundTopType.IrrigationCanalEmpty)
                            {
                                if (irrigationCanalsToCheck.Contains(neighTile) == false)
                                {
                                    irrigationCanalsToCheck.Add(neighTile);
                                }
                            }
                            else if (neighTile.GroundTopType == GroundTopType.IrrigationCanalFull)
                            {
                                if (neighTile.IrrigationStrength < irrigationCanalTile.IrrigationStrength - 1)
                                {
                                    if (irrigationCanalsToCheck.Contains(neighTile) == false)
                                    {
                                        irrigationCanalsToCheck.Add(neighTile);
                                    }
                                }
                            }
                        }
                    }
                    else
                    {
                        irrigationCanalTile.GroundTopType = GroundTopType.IrrigationCanalEmpty;

                        foreach(var neighTile in irrigationCanalTile.GetNeighbourTiles())
                        {
                            if(neighTile.GroundTopType == GroundTopType.IrrigationCanalFull)
                            {
                                if (irrigationCanalsToCheck.Contains(neighTile) == false)
                                {
                                    irrigationCanalsToCheck.Add(neighTile);
                                }
                            }
                        }
                    }

                    irrigationCanalsToCheck.Remove(irrigationCanalTile);
                }
            }
        }

        public override void Render()
        {
            World.RenderUpdate();

            bool isOverlayActive = OverlayManager.IsDefaultOverlayActive == false;

            if (isOverlayActive)
            {
                Engine.Graphics.GraphicsDevice.SetRenderTarget(_overlayRenderTarget);
                Engine.Graphics.GraphicsDevice.Clear(Engine.ClearColor);
            }
            else
            {
                Penumbra.BeginDraw();
            }

            // Строения
            RenderManager.BeginMeshBatch(BlendState.AlphaBlend, SamplerState.PointClamp, RenderManager.MainCamera.Transformation);

            // Основные тайлмапы
            if (WorldState.LastSeasonAlpha > 0)
            {
                switch (WorldState.LastSeason)
                {
                    case Season.Autumn:
                        World.RenderAutumnGroundTileMap(WorldState.LastSeasonAlpha);
                        break;
                    case Season.Summer:
                        World.RenderSummerGroundTileMap(WorldState.LastSeasonAlpha);
                        break;
                    case Season.Winter:
                        World.RenderWinterGroundTileMap(WorldState.LastSeasonAlpha);
                        break;
                    case Season.Spring:
                        World.RenderSpringGroundTileMap(WorldState.LastSeasonAlpha);
                        break;
                }
            }

            if (WorldState.CurrentSeasonAlpha > 0)
            {
                switch (WorldState.CurrentSeason)
                {
                    case Season.Autumn:
                        World.RenderAutumnGroundTileMap(WorldState.CurrentSeasonAlpha);
                        break;
                    case Season.Summer:
                        World.RenderSummerGroundTileMap(WorldState.CurrentSeasonAlpha);
                        break;
                    case Season.Winter:
                        World.RenderWinterGroundTileMap(WorldState.CurrentSeasonAlpha);
                        break;
                    case Season.Spring:
                        World.RenderSpringGroundTileMap(WorldState.CurrentSeasonAlpha);
                        break;
                }
            }

            World.RenderGroundTopTileMap();

            WaterChunkManager.Render();

            World.RenderSurfaceTileMap();
            World.RenderBlockTileMap();

            entityLayer.Render();

            // Предметы
            World.RenderItemTileMap();

            CreatureLayer.Render();

            SmokeManager.Render();

            PrecipitationManager.Render();

            RenderManager.EndMeshBatch();

            if (isOverlayActive)
            {
                Engine.Graphics.GraphicsDevice.SetRenderTarget(null);
                Engine.Graphics.GraphicsDevice.Clear(Engine.ClearColor);

                RenderManager.SpriteBatch.Begin(
                    SpriteSortMode.Deferred,
                    BlendState.AlphaBlend,
                    SamplerState.PointClamp,
                    null, null,
                    _overlayGrayscaleEffect);

                RenderManager.SpriteBatch.Draw(_overlayRenderTarget, new Rectangle(0, 0, Engine.Width, Engine.Height), Color.White);

                RenderManager.SpriteBatch.End();
            }
            else
            {
                Penumbra.Draw(Engine.GameTime);
            }

            RenderManager.SpriteBatch.Begin(
                SpriteSortMode.Deferred,
                BlendState.AlphaBlend,
                SamplerState.PointClamp,
                null, null, null, RenderManager.MainCamera.Transformation);

            StormManager.Render();

            BuildingRangeRenderer.Render();

            if (ShowWaterChunks)
            {
                WaterChunkManager.DebugRender();
            }

            if (MouseTile?.WaterChunk != null)
            {
                MouseTile.WaterChunk.DebugRender();
            }

            OverlayManager.Render();

            World.RenderMarkTileMap();

            creatureNameRenderer.Render();

            WorldManager.Render();

            PlayerTools.Render();

            EnergyManager.Render();

            MessageManager.Render();

            RenderManager.SpriteBatch.End();

            RenderManager.SpriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.PointClamp, null,
                Engine.RasterizerState);

            uiRootNode.Render();

            RenderManager.SpriteBatch.End();
        }

        private static void LoadInventoryItems(Inventory inventory, List<Tuple<int, int, float>> items)
        {
            if (items == null)
                return;

            foreach (var itemContainer in items)
            {
                Item item = ItemDatabase.GetItemById(itemContainer.Item1);

                if (item == null)
                    continue;

                int factWeight = itemContainer.Item2;
                if (factWeight == 0)
                    continue;

                float durability = itemContainer.Item3;

                inventory.AddCargo(new ItemContainer(item, factWeight, durability));
            }
        }

        public void AddEntity(Entity entity)
        {
            Entities.Register(entity);
            entityLayer.Add(entity);
        }

        public IEnumerable<Entity> GetSceneBuildingEntities()
        {
            foreach (Entity entity in entityLayer.Entities)
            {
                if (entity.IsRemoved == false && entity.GetBuildingPlacement() != null)
                    yield return entity;
            }
        }

        public void AddEntity(Entity entity, Tile tile)
        {
            tile.Entity = entity;
            Entities.Register(entity);
            entityLayer.Add(entity);
        }

        // A save made by a broken game could repeat an id: the entity keeps a new one, links to the old one are lost.
        private static void RestoreEntityId(Entity entity, int savedId)
        {
            if (savedId != 0 && Entities.Restore(entity, savedId) == false)
            {
                Program.WriteWarningLog($"Entity id {savedId} from the save is already taken, {entity.Id} is used instead");
            }
        }

        private void UpdateMouseWorldPosition()
        {
            float mposx = (MInput.Mouse.X - Engine.HalfWidth) / RenderManager.MainCamera.Zoom;
            float mposy = (MInput.Mouse.Y - Engine.HalfHeight) / RenderManager.MainCamera.Zoom;

            MouseWorldPosition = new Vector2((int)mposx + RenderManager.MainCamera.Position.X, (int)mposy + RenderManager.MainCamera.Position.Y);
        }

        private void UpdateMouseTilePosition()
        {
            Vector2 globalPos = MouseWorldPosition;
            int x = (int)globalPos.X / Engine.TILE_SIZE;
            int y = (int)globalPos.Y / Engine.TILE_SIZE;

            if (x < 0)
                x = 0;
            else if (x >= World.Width)
                x = World.Width - 1;

            if (y < 0)
                y = 0;
            else if (y >= World.Height)
                y = World.Height - 1;

            MouseTile = World.GetTileAt(x, y);
            MouseTilePosition = new Vector2(x * Engine.TILE_SIZE, y * Engine.TILE_SIZE);
        }

        public Settler SpawnSettler(int x, int y, SettlerInfo settlerInfo, Dictionary<Item, bool> foodRationFilters = null)
        {
            Settler settler = new Settler(settlerInfo, WorldManager.SettlerBeverageRation);
            settler.Position.X = x * Engine.TILE_SIZE;
            settler.Position.Y = y * Engine.TILE_SIZE;
            WorldManager.AddCreature(settler.Get<SettlerCmp>());
            Entities.Register(settler);
            CreatureLayer.Add(settler);

            if (foodRationFilters != null)
            {
                SettlerCmp settlerCmp = settler.Get<SettlerCmp>();

                foreach (var kvp in foodRationFilters)
                {
                    settlerCmp.FoodRation.SetFilter(kvp.Key, kvp.Value);
                }
            }

            return settler;
        }

        public AnimalCmp SpawnAnimal(int tileX, int tileY, AnimalTemplate animalTemplate, int daysUntilAging)
        {
            Entity animal = animalTemplate.CreateEntity(tileX, tileY, daysUntilAging);

            WorldManager.AddCreature(animal.Get<AnimalCmp>());
            Entities.Register(animal);
            CreatureLayer.Add(animal);

            return animal.Get<AnimalCmp>();
        }

        // The tracker subscribes before Begin, so the items loaded with the world are registered too
        private void CreateWorld(WorldSaveData worldSaveData)
        {
            World = new World(WorldSize, WorldSize, worldSaveData);
            new TileItemTracker(World.TileItems, WorldManager, TotalResourcesChart);
            World.Begin(worldSaveData);
        }

        public void SaveGame(string saveName, bool isAutosave)
        {
            // removing old saves
            if (isAutosave)
            {
                try
                {
                    Dictionary<DateTime, string> dateTimeSavePair = new Dictionary<DateTime, string>();
                    string[] saveFiles = Directory.GetFiles(Path.Combine(Engine.GetGameDirectory(), "Saves", WorldName));
                    foreach (var saveFile in saveFiles)
                    {
                        if (saveFile.EndsWith("_info"))
                        {
                            SaveInfo saveInfo = JsonConvert.DeserializeObject<SaveInfo>(File.ReadAllText(saveFile));

                            if (saveInfo.IsAutosave)
                            {
                                dateTimeSavePair.Add(DateTime.Parse(saveInfo.DateTime), saveFile);
                            }
                        }
                    }

                    int startFrom = 4;
                    if (dateTimeSavePair.Count > startFrom)
                    {
                        List<DateTime> orderedDatesList = dateTimeSavePair.Keys.OrderByDescending(d => d).ToList();

                        for (int i = startFrom; i < orderedDatesList.Count; i++)
                        {
                            string saveFileName = dateTimeSavePair[orderedDatesList[i]];
                            saveFileName = saveFileName.Substring(0, saveFileName.Length - "_info".Length);

                            if (File.Exists(saveFileName))
                            {
                                File.Delete(saveFileName);
                            }

                            if (File.Exists(saveFileName + "_info"))
                            {
                                File.Delete(saveFileName + "_info");
                            }
                        }
                    }
                }
                catch (Exception e)
                {

                }
            }

            // creating new save
            SaveManager saveManager = new StorageSaveManager(Path.Combine("Saves", WorldName), saveName);
            saveManager.Data.WorldManagerSaveData = WorldManager.GetSaveData();
            saveManager.Data.WorldSaveData = World.GetSaveData();
            saveManager.Data.WorldStateSaveData = WorldState.GetSaveData();
            saveManager.Data.ProgressTreeSaveData = ProgressTree.GetSaveData();
            saveManager.Data.WorldSize = WorldSize;
            saveManager.Data.NomadsManagerSaveData = NomadsManager.GetSaveData();
            saveManager.Data.NextEntityId = Entities.NextId;

            saveManager.Data.IrrigationCanalsToCheck = new List<Point>();
            foreach (var tile in irrigationCanalsToCheck)
            {
                saveManager.Data.IrrigationCanalsToCheck.Add(new Point(tile.X, tile.Y));
            }

            saveManager.Data.BuildingSaveDatas = new List<BuildingSaveData>();
            foreach (var entity in entityLayer.Entities)
            {
                if (entity.IsRemoved)
                    continue;

                BuildingSaveData buildingSaveData = entity.GetBuildingSaveData();
                if (buildingSaveData != null)
                {
                    saveManager.Data.BuildingSaveDatas.Add(buildingSaveData);
                }
            }

            saveManager.Data.CreatureSaveDatas = new List<CreatureSaveData>();
            foreach (var entity in CreatureLayer.Entities)
            {
                if (entity.IsRemoved)
                    continue;

                SettlerCmp settlerCmp = entity.Get<SettlerCmp>();
                if (settlerCmp != null)
                {
                    saveManager.Data.CreatureSaveDatas.Add(settlerCmp.GetSaveData());
                    continue;
                }

                AnimalCmp animalCmp = entity.Get<AnimalCmp>();
                if (animalCmp != null)
                {
                    saveManager.Data.CreatureSaveDatas.Add(animalCmp.GetSaveData());
                }
            }

            saveManager.Data.WaterChunkSaveDatas = new List<WaterChunkSaveData>();
            foreach (var waterChunk in WaterChunkManager.WaterChunks)
            {
                saveManager.Data.WaterChunkSaveDatas.Add(waterChunk.GetSaveData());
            }

            saveManager.Data.ResourcesLimits = ResourcesLimitManager.GetSaveData();

            saveManager.Data.UnlockedAchievements = AchievementManager.GetUnlockedAchievements();

            saveManager.Info.DateTime = DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss");
            saveManager.Info.GameVersion = Engine.GameVersion;
            saveManager.Info.IsAutosave = isAutosave;

            saveManager.Save();
        }

        private void OnScreenSizeChangedCallback(int width, int height)
        {
            _overlayRenderTarget?.Dispose();

            _overlayRenderTarget = new RenderTarget2D(Engine.Graphics.GraphicsDevice, Engine.Width, Engine.Height);
        }

        public override void End()
        {
            base.End();

            WeatherSoundManager.Dispose();

            _overlayRenderTarget?.Dispose();

            _overlayRenderTarget = null;

            // Its render targets left to the finalizer would wait for the main thread to delete them.
            Penumbra.Dispose();

            Engine.Instance.OnScreenSizeChanged -= OnScreenSizeChangedCallback;
        }

    }
}
