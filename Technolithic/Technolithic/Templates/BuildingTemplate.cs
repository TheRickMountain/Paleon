using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Technolithic
{
    public enum BuildingType
    {
        Hut,
        Gate,
        Crafter,
        Wall,
        Stockpile,
        FarmPlot,
        FishingPlace,
        FishTrap,
        WindPoweredEnergySource,
        CreaturePoweredEnergySource,
        Deposit,
        IrrigationCanal,
        DestructIrrigationCanal,
        BeeHive,
        TimeMachine,
        AnimalPen,
        Mine,
        Lighter,
        Noria,
        Surface,
        DestructSurface,
        DestructWall,
        Farmland,
        DestructFarmland,
        TradingPost,
        None
    }

    public enum BuildingCategory
    {
        Wall,
        Floor,
        Settlement,
        Production,
        Storage,
        Agriculture,
        Food,
        Metallurgy,
        Mechanisms,
        Mining,
        Knowledge,
        Medicine,
        None
    }

    public class BuildingTemplate
    {
        public string Name { get; private set; }

        public string Description { get; private set; }

        public Dictionary<Direction, MyTexture> Icons { get; private set; }
        public Dictionary<Direction, MyTexture> Textures { get; private set; }

        public int Width { get; private set; }
        public int Height { get; private set; }

        public BuildingType BuildingType { get; private set; }
        public ITileChange TileChange { get; private set; }
        public bool RemovesTileLayer => TileChange is RemoveTileLayer;
        public bool IsAllowedOnFarmland => BuildingType == BuildingType.FarmPlot || BuildingType == BuildingType.DestructFarmland;
        public BuildingCategory BuildingCategory { get; private set; }
        public LaborType BuildingLaborType { get; private set; }
        public ToolType BuildingToolType { get; private set; }

        public bool ConnectWithOtherBlocks { get; private set; }

        public int TilesetOffset { get; private set; }

        public bool Animated { get; private set; }
        // Frames per second of the working animation
        public int AnimationSpeed { get; private set; } = 5;
        // Pixels the top edge leans at full wind strength before gusts and swings; 0 does not sway
        public float SwayAmplitude { get; private set; }
        public bool Rotatable { get; private set; }
        public bool Cloneable { get; private set; }

        public bool LetLight { get; private set; }

        public int TextureWidth { get; private set; }
        public int TextureHeight { get; private set; }

        public Dictionary<Item, int> BuildingRecipe { get; private set; }

        public bool RequireBuilding { get; private set; }

        public int ConstructionTime { get; private set; }

        public bool[,] WalkablePattern;
        public bool[,] TargetPattern;
        public char[,] GroundPattern;

        public bool ShowItemOnTop { get; private set; }

        public JObject JObject { get; private set; }

        public string Json { get; private set; }


        public LightEmitter LightEmitter { get; private set; }
        public FuelConsumer FuelConsumer { get; private set; }
        public EnergyConsumer EnergyConsumer { get; private set; }
        public EnergySourceData EnergySourceData { get; private set; }
        public Storage Storage { get; private set; }
        public Trap Trap { get; private set; }
        public Assignable Assignable { get; private set; }
        public Deposit Deposit { get; private set; }
        public MineData MineData { get; private set; }
        public Crafter Crafter { get; private set; }
        public BeeHiveData BeeHiveData { get; private set; }
        public AnimalPenData AnimalPenData { get; private set; }
        public PlantData PlantData { get; private set; }
        public SmokeGeneratorData SmokeGeneratorData { get; private set; }
        public SurfaceData SurfaceData { get; private set; }
        public WallData WallData { get; private set; }

        public bool IsDestructible { get; private set; }
        
        public MovementSpeed MovementSpeed { get; private set; }

        public MovementSpeedSource MovementSpeedSource => new MovementSpeedSource(Name, MovementSpeed);

        public int Range { get; private set; }

        public string GetInformation()
        {
            string baseInfo = $"{Name}\n/c[#919090]{Description}/cd";

            if(Storage != null)
            {
                baseInfo += "/c[#3690FF]" + Storage.GetInformation() + "/cd";
            }

            if(Assignable != null)
            {
                baseInfo += "/c[#3690FF]" + Assignable.GetInformation() + "/cd";
            }

            if(EnergyConsumer != null)
            {
                baseInfo += "/c[#3690FF]" + EnergyConsumer.GetInformation() + "/cd";
            }

            if (EnergySourceData != null)
            {
                baseInfo += "/c[#3690FF]" + EnergySourceData.GetInformation() + "/cd";
            }

            if(MineData != null)
            {
                baseInfo += "/c[#3690FF]" + MineData.GetInformation() + "/cd";
            }

            if (IsFloor && MovementSpeed.IsSet)
            {
                baseInfo += $"\n/c[#3690FF]{Localization.GetLocalizedText("travel_speed")}: {GetFloorSpeed(WeatherConditions.None)}%";

                if (MovementSpeed.GetChange(WeatherConditions.Rain) != 0)
                    baseInfo += $" ({Localization.GetLocalizedText("in_rain")}: {GetFloorSpeed(WeatherConditions.Rain)}%)";

                baseInfo += "/cd";
            }

            IReadOnlyList<Item> tools = GetBuildingTools();
            if (tools.Count > 0)
            {
                baseInfo += $"\n/c[#3690FF]{Localization.GetLocalizedText("optional_tools")}: {string.Join(", ", tools.Select(tool => tool.Name))}/cd";
            }

            return baseInfo;
        }

        // Creatures walk on it, and buildings stand on it.
        public bool IsFloor => BuildingType == BuildingType.Surface || BuildingType == BuildingType.Farmland;

        private int GetFloorSpeed(WeatherConditions weather)
        {
            return MovementSpeedRules.Calculate(MovementSpeed.NotSet, MovementSpeed, weather);
        }

        // Tools that speed up building it; for now none of them is required.
        public IReadOnlyList<Item> GetBuildingTools()
        {
            if (BuildingToolType == ToolType.None)
                return Array.Empty<Item>();

            return ItemDatabase.Tools[CreatureType.Settler][BuildingToolType]
                .Concat(ItemDatabase.Tools[CreatureType.Animal][BuildingToolType])
                .OrderBy(tool => tool.Tool.Level)
                .ToList();
        }

        public BuildingTemplate(string json)
        {
            Json = json.Split('.')[0];

            JObject = JObject.Parse(File.ReadAllText(Path.Combine(Engine.ContentDirectory, "Buildings", json)));

            Name = Localization.GetLocalizedText(JObject["name_key"].Value<string>());
            Description = Localization.GetLocalizedText(JObject["description_key"].Value<string>());

            BuildingType = (BuildingType)Enum.Parse(typeof(BuildingType), JObject["type"].Value<string>());
            TileChange = CreateTileChange();
            BuildingCategory = (BuildingCategory)Enum.Parse(typeof(BuildingCategory), JObject["category"].Value<string>());
            BuildingLaborType = GetJsonParameter(JObject, "buildingLaborType", LaborType.Build);
            BuildingToolType = GetJsonParameter(JObject, "buildingToolType", ToolType.None);

            ConstructionTime = JObject["constructionTime"].Value<int>();

            Icons = new Dictionary<Direction, MyTexture>();

            MovementSpeed = MovementSpeed.Parse(JObject["movementSpeed"], JObject["movementSpeedModifiers"], json);

            Range = JObject["range"].IsNullOrEmpty() ? 0 : JObject["range"].Value<int>();

            Cloneable = JObject["cloneable"].Value<bool>();

            switch (BuildingType)
            {
                case BuildingType.Wall:
                    {
                        TilesetOffset = JObject["tilesetOffset"].Value<int>();
                        LetLight = JObject["letLight"].Value<bool>();

                        ConnectWithOtherBlocks = JObject["connectWithOtherBlocks"].Value<bool>();

                        Icons.Add(Direction.DOWN, ResourceManager.GetTexture("block_tileset").GetSubtexture(0, TilesetOffset, 16, 16));

                        bool walkable = JObject["walkable"].Value<bool>();

                        WalkablePattern = new bool[,] { { walkable } };
                        TargetPattern = new bool[,] { { false } };
                        RequireBuilding = true;

                        Animated = false;

                        Width = 1;
                        Height = 1;
                    }
                    break;
                default:
                    {
                        Rotatable = JObject["rotatable"].Value<bool>();

                        Textures = new Dictionary<Direction, MyTexture>();

                        // Removal sites only show the destruction mark, so they have no texture.
                        if (RemovesTileLayer == false)
                        {
                            LoadTextures();
                        }

                        Width = JObject["width"].Value<int>();
                        Height = JObject["height"].Value<int>();

                        WalkablePattern = new bool[Width, Height];
                        TargetPattern = new bool[Width, Height];

                        for (int x = 0; x < Width; x++)
                        {
                            for (int y = 0; y < Height; y++)
                            {
                                bool walkable = JObject["walkable_pattern"][y][x].Value<bool>();
                                bool target = JObject["target_pattern"][y][x].Value<bool>();
                                WalkablePattern[x, y] = walkable;
                                TargetPattern[x, y] = target;
                            }
                        }

                        Animated = JObject["animated"].Value<bool>();

                        if (JObject["animationSpeed"].IsNullOrEmpty() == false)
                            AnimationSpeed = JObject["animationSpeed"].Value<int>();

                        if (JObject["swayAmplitude"].IsNullOrEmpty() == false)
                            SwayAmplitude = JObject["swayAmplitude"].Value<float>();

                        RequireBuilding = JObject["requireBuilding"].Value<bool>();
                    }
                    break;
            }

            GroundPattern = new char[Width, Height];

            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    GroundPattern[x, y] = JObject["ground_pattern"][y][x].Value<char>();
                }
            }

            IsDestructible = JObject["destructible"].Value<bool>();

            if(!JObject["crafter"].IsNullOrEmpty())
            {
                Crafter = new Crafter(this);
            }

            if (!JObject["show_item_on_top"].IsNullOrEmpty())
            {
                ShowItemOnTop = JObject["show_item_on_top"].Value<bool>();
            }

            BuildingRecipe = new Dictionary<Item, int>();

            if (JObject["ingredients"].IsNullOrEmpty() == false)
            {
                foreach (var ingredient in JObject["ingredients"])
                {
                    Item item = ItemDatabase.GetItemByName(ingredient["item"].Value<string>());
                    int weight = ingredient["weight"].Value<int>();

                    BuildingRecipe.Add(item, weight);
                }
            }

            if(!JObject["fuelConsumer"].IsNullOrEmpty())
            {
                List<Item> requiredFuel = new List<Item>();

                foreach (var fuel in JObject["fuelConsumer"]["fuel"])
                {
                    Item item = ItemDatabase.GetItemByName(fuel.Value<string>());

                    requiredFuel.Add(item);
                }

                float energyConsumption = JObject["fuelConsumer"]["energy_consumption"].Value<float>();

                FuelConsumer = new FuelConsumer(requiredFuel, energyConsumption);
            }

            if (!JObject["EnergyConsumer"].IsNullOrEmpty())
            {
                EnergyConsumer = JsonSerializer.CreateDefault().Deserialize<EnergyConsumer>(JObject["EnergyConsumer"].CreateReader());
            }

            if(!JObject["EnergySourceData"].IsNullOrEmpty())
            {
                EnergySourceData = JsonSerializer.CreateDefault().Deserialize<EnergySourceData>(JObject["EnergySourceData"].CreateReader());
            }

            if(!JObject["beeHive"].IsNullOrEmpty())
            {
                BeeHiveData = new BeeHiveData(JObject);
            }

            if(!JObject["smokeGenerator"].IsNullOrEmpty())
            {
                SmokeGeneratorData = new SmokeGeneratorData(JObject["smokeGenerator"]["x"].Value<float>(),
                    JObject["smokeGenerator"]["y"].Value<float>());
            }

            if(!JObject["plant"].IsNullOrEmpty())
            {
                PlantData = new PlantData(JObject);
            }

            if(!JObject["lightEmitter"].IsNullOrEmpty())
            {
                int radius = JObject["lightEmitter"]["radius"].Value<int>();
                LightEmitter = new LightEmitter(radius);
            }

            if(!JObject["storage"].IsNullOrEmpty())
            {
                Storage = new Storage(this);
            }

            if(!JObject["trap"].IsNullOrEmpty())
            {
                Trap = new Trap(JObject);
            }

            if(!JObject["assignable"].IsNullOrEmpty())
            {
                Assignable = new Assignable(JObject);
            }

            if(!JObject["animalPen"].IsNullOrEmpty())
            {
                AnimalPenData = new AnimalPenData(JObject);
            }

            if(!JObject["deposit"].IsNullOrEmpty())
            {
                Deposit = new Deposit(JObject);
            }

            if(!JObject["MineData"].IsNullOrEmpty())
            {
                MineData = JsonSerializer.CreateDefault().Deserialize<MineData>(JObject["MineData"].CreateReader());
            }

            if (!JObject["SurfaceData"].IsNullOrEmpty())
            {
                SurfaceData = JsonSerializer.CreateDefault().Deserialize<SurfaceData>(JObject["SurfaceData"].CreateReader());
            }

            if (!JObject["WallData"].IsNullOrEmpty())
            {
                WallData = JsonSerializer.CreateDefault().Deserialize<WallData>(JObject["WallData"].CreateReader());
            }

            if(PlantData != null)
            {
                Icons[Direction.DOWN] = PlantData.Icon;
            }
        }

        private T GetJsonParameter<T>(JObject jobject, string parameter, T defaultValue) where T : struct, IConvertible
        {
            if(jobject[parameter].IsNullOrEmpty())
            {
                return defaultValue;
            }
            else
            {
                return (T)Enum.Parse(typeof(T), jobject[parameter].Value<string>());
            }
        }

        public Entity CreateEntity(Tile[,] tiles, Direction direction, bool completeImmediately, float currentFuelCondition)
        {
            if (TileChange != null && (completeImmediately || RequireBuilding == false))
            {
                foreach (Tile tile in tiles)
                {
                    TileChange.Apply(tile);
                }

                return null;
            }

            Entity entity = new Entity();

            ConstructionSiteCmp constructionSite = null;
            BuildingCmp buildingCmp = null;

            if (completeImmediately == false && RequireBuilding)
            {
                constructionSite = new ConstructionSiteCmp(this, direction);
                entity.Add(constructionSite);
            }
            else
            {
                buildingCmp = CreateBuildingCmp(direction);
                entity.Add(buildingCmp);
            }

            switch(direction)
            {
                case Direction.DOWN:
                case Direction.UP:
                    entity.Add(new SelectableCmp(0, 0, Width * Engine.TILE_SIZE, Height * Engine.TILE_SIZE, SelectableType.Building));
                    break;
                case Direction.LEFT:
                case Direction.RIGHT:
                    entity.Add(new SelectableCmp(0, 0, Height * Engine.TILE_SIZE, Width * Engine.TILE_SIZE, SelectableType.Building));
                    break;
            }

            if (constructionSite != null)
            {
                constructionSite.Place(tiles);
            }
            else
            {
                buildingCmp.Place(tiles, currentFuelCondition);
                buildingCmp.CompleteBuilding();
            }

            return entity;
        }

        private void LoadTextures()
        {
            string textureName = JObject["texture"]["name"].Value<string>();
            TextureWidth = JObject["texture"]["width"].Value<int>();
            TextureHeight = JObject["texture"]["height"].Value<int>();

            if (Rotatable)
            {
                Textures.Add(Direction.DOWN, ResourceManager.GetTexture(textureName + "_down"));
                Textures.Add(Direction.UP, ResourceManager.GetTexture(textureName + "_up"));
                Textures.Add(Direction.LEFT, ResourceManager.GetTexture(textureName + "_left"));
                Textures.Add(Direction.RIGHT, ResourceManager.GetTexture(textureName + "_right"));

                Icons.Add(Direction.DOWN, Textures[Direction.DOWN].GetSubtexture(0, 0, TextureWidth, TextureHeight));
                Icons.Add(Direction.UP, Textures[Direction.UP].GetSubtexture(0, 0, TextureWidth, TextureHeight));
                Icons.Add(Direction.LEFT, Textures[Direction.LEFT].GetSubtexture(0, 0, TextureHeight, TextureWidth));
                Icons.Add(Direction.RIGHT, Textures[Direction.RIGHT].GetSubtexture(0, 0, TextureHeight, TextureWidth));
            }
            else
            {
                Textures.Add(Direction.DOWN, ResourceManager.GetTexture(textureName));

                Icons.Add(Direction.DOWN, Textures[Direction.DOWN].GetSubtexture(0, 0, TextureWidth, TextureHeight));
            }
        }

        private ITileChange CreateTileChange()
        {
            switch (BuildingType)
            {
                case BuildingType.Surface:
                    return new PlaceTileLayer(TileLayers.Surface, this);
                case BuildingType.DestructSurface:
                    return new RemoveTileLayer(TileLayers.Surface);
                case BuildingType.Wall:
                    return new PlaceTileLayer(TileLayers.Wall, this);
                case BuildingType.DestructWall:
                    return new RemoveTileLayer(TileLayers.Wall);
                case BuildingType.Farmland:
                    return new PlaceTileLayer(TileLayers.Farmland, this);
                case BuildingType.DestructFarmland:
                    return new RemoveTileLayer(TileLayers.Farmland);
                case BuildingType.IrrigationCanal:
                    return new PlaceTileLayer(TileLayers.IrrigationCanal, this);
                case BuildingType.DestructIrrigationCanal:
                    return new RemoveTileLayer(TileLayers.IrrigationCanal);
            }

            return null;
        }

        public BuildingCmp CreateBuildingCmp(Direction direction)
        {
            switch (BuildingType)
            {
                case BuildingType.Hut:
                    return new HutBuildingCmp(this, direction);
                case BuildingType.Crafter:
                    return new CrafterBuildingCmp(this, direction);
                case BuildingType.Stockpile:
                    return new StorageBuildingCmp(this, direction);
                case BuildingType.FarmPlot:
                    return new FarmPlot(this, direction);
                case BuildingType.Gate:
                    return new GateCmp(this, direction);
                case BuildingType.FishingPlace:
                    return new FishingPlaceCmp(this, direction);
                case BuildingType.FishTrap:
                    return new FishTrap(this, direction);
                case BuildingType.Deposit:
                    return new DepositCmp(this, direction);
                case BuildingType.WindPoweredEnergySource:
                    return new WindPoweredEnergySourceCmp(this, direction);
                case BuildingType.CreaturePoweredEnergySource:
                    return new CreaturePoweredEnergySource(this, direction);
                case BuildingType.BeeHive:
                    return new BeeHiveBuildingCmp(this, direction);
                case BuildingType.TimeMachine:
                    return new TimeMachine(this, direction);
                case BuildingType.AnimalPen:
                    return new AnimalPenBuildingCmp(this, direction);
                case BuildingType.Mine:
                    return new MineBuildingCmp(this, direction);
                case BuildingType.Lighter:
                    return new LighterCmp(this, direction);
                case BuildingType.Noria:
                    return new NoriaBuildingCmp(this, direction);
                case BuildingType.TradingPost:
                    return new TradingPostBuildingCmp(this, direction);
                case BuildingType.None:
                    return new BuildingCmp(this, direction);
            }

            return null;
        }

    }
}
