using Microsoft.Xna.Framework;
using System.Collections.Generic;
using System.Linq;

namespace Technolithic
{
    // The player's current tool and selection with their previews. Reads input once per frame, outside the simulation.
    public class PlayerTools
    {
        public MyAction CurrentAction { get; private set; }

        public BuildingTemplate CurrentBuildingTemplate { get; private set; }

        public BuildingSaveData BuildingSaveDataForCopy { get; set; } // used to copy settings

        private BuildingManager buildingManager;

        private Tile firstSelectedTile;

        private NewSprite tileSelector;
        private NewSprite tileSelectorIcon;
        private Rectangle selectedRectangle = Rectangle.Empty;

        private EntitySelector entitySelector;

        private Direction currentBuildingDirection = Direction.DOWN;
        private char[,] buildingGroundPatternMatrix = null;
        private NewSprite buildingImage;
        private NewSprite rotateImage;
        private AnimatedSprite pickSprite;

        private SelectableCmp selectedSelectable;
        private Tile oldSelectedTile;

        private Queue<SelectableCmp> selectablesQueue = new Queue<SelectableCmp>();

        public PlayerTools()
        {
            buildingManager = new BuildingManager();

            tileSelector = new NewSprite();
            tileSelector.Texture = TextureBank.UITexture.GetSubtexture(176, 0, 16, 16);
            tileSelectorIcon = new NewSprite();

            entitySelector = new EntitySelector();

            buildingImage = new NewSprite();
            buildingImage.IsCentered = true;
            buildingImage.Color = Color.White * 0.5f;

            rotateImage = new NewSprite();
            rotateImage.Texture = ResourceManager.RotateSprite;

            pickSprite = new AnimatedSprite(16, 16);
            pickSprite.Add("idle", new Animation(ResourceManager.PickAnimation, 8, 0, 16, 16, 0, 0));
            pickSprite.Active = false;
        }

        public void Update()
        {
            if (MInput.Mouse.PressedRightButton)
            {
                SetMyAction(MyAction.None, null);
            }

            if (!GameplayScene.MouseOnUI)
            {
                tileSelector.Position = GameplayScene.MouseTilePosition;
                tileSelectorIcon.Position = GameplayScene.MouseTilePosition;

                switch (CurrentAction)
                {
                    case MyAction.Build:
                        DoBuildAction();
                        break;
                    default:
                        DoLaborAction(CurrentAction);
                        break;
                }
            }

            if (pickSprite.Active)
            {
                pickSprite.Update();
                if (pickSprite.CurrentAnimation.IsLastFrame)
                {
                    pickSprite.Active = false;
                }
            }
        }

        public Tile GetBoundedBuildingTemplateTile()
        {
            int x = GameplayScene.MouseTile.X;
            int y = GameplayScene.MouseTile.Y;

            int worldWidth = GameplayScene.Instance.World.Width;
            int worldHeight = GameplayScene.Instance.World.Height;

            int buildingWidth = buildingGroundPatternMatrix.GetLength(0);
            int buildingHeight = buildingGroundPatternMatrix.GetLength(1);

            if (x + buildingWidth >= worldWidth)
            {
                x = worldWidth - buildingWidth;
            }

            if (y + buildingHeight >= worldHeight)
            {
                y = worldHeight - buildingHeight;
            }

            return GameplayScene.Instance.World.GetTileAt(x, y);
        }

        public void Render()
        {
            switch (CurrentAction)
            {
                case MyAction.Build:
                    if (CurrentBuildingTemplate != null)
                    {
                        if(CurrentBuildingTemplate.Rotatable)
                        {
                            rotateImage.Position = GameplayScene.MouseWorldPosition - (Vector2.One * Engine.TILE_SIZE * 2);
                            rotateImage.Render();
                        }

                        int imageYOffset = buildingGroundPatternMatrix.GetLength(1) * Engine.TILE_SIZE - buildingImage.Texture.Height;
                        int imageXOffset = (buildingGroundPatternMatrix.GetLength(0) * Engine.TILE_SIZE - buildingImage.Texture.Width) / 2;

                        Tile buildingTemplateTile = GetBoundedBuildingTemplateTile();

                        buildingImage.Position = new Vector2((buildingTemplateTile.X * Engine.TILE_SIZE) + imageXOffset + buildingImage.Texture.Width / 2,
                            (buildingTemplateTile.Y * Engine.TILE_SIZE) + imageYOffset + buildingImage.Texture.Height / 2);

                        foreach (var checkTile in GetTilesCoveredByBuildingTemplate(buildingTemplateTile))
                        {
                            Color color = Engine.YELLOW_GREEN;
                            if (buildingManager.CheckTileByGroundPattern(CurrentBuildingTemplate, buildingGroundPatternMatrix,
                                buildingTemplateTile, checkTile) == false)
                            {
                                color = Color.Red;
                            }

                            RenderManager.HollowRect(checkTile.X * Engine.TILE_SIZE, checkTile.Y * Engine.TILE_SIZE,
                                    Engine.TILE_SIZE, Engine.TILE_SIZE, color);
                        }

                        buildingImage.Render();
                    }
                    break;
                case MyAction.None:
                    {
                        if(selectedRectangle != Rectangle.Empty)
                        {
                            RenderManager.BorderRect(
                                new Rectangle(selectedRectangle.X + 1, selectedRectangle.Y + 1, selectedRectangle.Width, selectedRectangle.Height), 
                                Color.Black);
                            RenderManager.BorderRect(selectedRectangle, Color.GreenYellow);
                        }
                        else
                        {
                            tileSelector.Render();
                        }

                        if (selectedSelectable != null)
                        {
                            entitySelector.Render(selectedSelectable.BoundingBox, Color.White);
                        }
                    }
                    break;
                default:
                    {
                        tileSelectorIcon.Render();

                        if (selectedRectangle != Rectangle.Empty)
                        {
                            RenderManager.HollowRect(selectedRectangle, Color.White);
                        }
                    }
                    break;

            }

            if (pickSprite.Active)
            {
                pickSprite.Render();
            }
        }

        public IEnumerable<Tile> GetTilesCoveredByBuildingTemplate(Tile buildingTemplateTile)
        {
            int x = buildingTemplateTile.X;
            int y = buildingTemplateTile.Y;

            int columns = buildingGroundPatternMatrix.GetLength(0);
            int rows = buildingGroundPatternMatrix.GetLength(1);

            for (int i = x; i < x + columns; i++)
            {
                for (int j = y; j < y + rows; j++)
                {
                    yield return GameplayScene.Instance.World.GetTileAt(i, j);
                }
            }
        }

        public void SetMyAction(MyAction myAction, MyTexture icon)
        {
            if (CurrentAction == myAction)
                return;

            CurrentAction = myAction;

            UnselectAllSettlers();
            selectedSelectable = null;
            selectablesQueue.Clear();
            firstSelectedTile = null;
            GameplayScene.UIRootNodeScript.CloseUnitCommandUI();

            switch (myAction)
            {
                case MyAction.Build:
                    tileSelector.Color = Color.White * 0f;

                    GameplayScene.UIRootNodeScript.CloseActionPanel();
                    break;
                case MyAction.None:
                    tileSelector.Color = Color.White;

                    GameplayScene.UIRootNodeScript.CloseActionPanel();
                    GameplayScene.UIRootNodeScript.CloseEntityPanel();
                    BuildingSaveDataForCopy = null;
                    break;
                default:
                    GameplayScene.UIRootNodeScript.CloseEntityPanel();

                    if (myAction == MyAction.Destruct)
                    {
                        GameplayScene.UIRootNodeScript.OpenDestructFiltersUI();
                    }

                    tileSelector.Color = Color.White * 0f;

                    tileSelectorIcon.Color = Color.White;
                    tileSelectorIcon.Texture = icon;
                    break;

            }
        }

        public void SetBuilding(BuildingTemplate buildingTemplate, Direction direction = Direction.DOWN)
        {
            currentBuildingDirection = direction;

            CurrentBuildingTemplate = buildingTemplate;

            if (CurrentBuildingTemplate != null)
            {
                buildingImage.Texture = CurrentBuildingTemplate.Icons[direction];

                buildingGroundPatternMatrix = Utils.RotateMatrix(CurrentBuildingTemplate.GroundPattern, direction);
            }
        }

        // A click on one tile: each next click on it selects the next thing there (creature, items, building, tile layers).
        public void SelectNext(Tile tile)
        {
            UnselectAllSettlers();

            selectedSelectable = GetNextSelectable(tile);

            OpenUIForSelectable(selectedSelectable);

            if (selectedSelectable?.SelectableType == SelectableType.Settler)
            {
                selectedSelectable.Entity.Get<SettlerCmp>().IsSelected = true;
            }
        }

        private SelectableCmp GetNextSelectable(Tile selectedTile)
        {
            // Если был выделен другой тайл, который не был до этого, то мы очищаем список Selectable
            if(selectedTile != oldSelectedTile)
            {
                selectablesQueue.Clear();

                oldSelectedTile = selectedTile;
            }

            if(selectablesQueue.Count == 0)
            {
                TryToFillSelectablesQueue(selectedTile, selectablesQueue);
            }

            if(selectablesQueue.Count > 0)
            {
                return selectablesQueue.Dequeue();
            }

            return null;
        }

        private void OpenUIForSelectable(SelectableCmp selectable)
        {
            if (selectable == null)
                return;

            switch (selectable.SelectableType)
            {
                case SelectableType.Animal:
                case SelectableType.Settler:
                    GameplayScene.UIRootNodeScript.OpenCreatureUI(selectable.Entity.Get<CreatureCmp>());
                    break;
                case SelectableType.Building:
                    {
                        ConstructionSiteCmp constructionSite = selectable.Entity.GetConstructionSite();
                        if (constructionSite != null)
                        {
                            GameplayScene.UIRootNodeScript.OpenConstructionSiteUI(constructionSite);
                        }
                        else
                        {
                            GameplayScene.UIRootNodeScript.OpenBuildingUI(selectable.Entity.Get<BuildingCmp>());
                        }
                    }
                    break;
                case SelectableType.ItemContainers:
                    TileInventorySelectable inventorySelectable = selectable as TileInventorySelectable;
                    GameplayScene.UIRootNodeScript.OpenItemStackUI(inventorySelectable.Inventory);
                    break;
                case SelectableType.TileLayer:
                    TileLayerSelectable layerSelectable = selectable as TileLayerSelectable;
                    GameplayScene.UIRootNodeScript.OpenTileLayerUI(layerSelectable.Tile, layerSelectable.Layer);
                    break;
            }
        }

        private void UnselectAllSettlers()
        {
            foreach (var settler in GetSelectedSettlers())
            {
                settler.IsSelected = false;
            }
        }

        private bool AnySelectedSettler()
        {
            return GetSelectedSettlers().Count() > 0;
        }

        private IEnumerable<SettlerCmp> GetSelectedSettlers()
        {
            foreach(var settler in GameplayScene.Instance.CreatureLayer.Entities
                .Where(x => x.Has<SettlerCmp>())
                .Select(x => x.Get<SettlerCmp>()))
            {
                if(settler.IsSelected)
                {
                    yield return settler;
                }
            }
        }

        private void ShowPickSprite(Tile tile, Color color)
        {
            pickSprite.RenderPosition = tile.GetAsVector() * Engine.TILE_SIZE;
            pickSprite.Active = true;
            pickSprite.Reset();
            pickSprite.Play("Idle");
            pickSprite.Color = color;
        }

        public void DisbandSelectedSettlers()
        {
            foreach (var settler in GetSelectedSettlers())
            {
                settler.Disband();
            }
        }

        public void MoveSelectedSettlersToTile(Tile targetTile)
        {
            if (targetTile == null)
                return;

            if (targetTile.IsWalkable == false)
                return;

            ShowPickSprite(targetTile, Color.GreenYellow);

            foreach (var settler in GetSelectedSettlers())
            {
                foreach (var checkTile in GetUnoccupiedTilesNearOf(targetTile))
                {
                    // Тайл находится вне досягаемости поселенца
                    if (settler.Movement.CurrentTile.GetRoomId() != checkTile.GetRoomId())
                        continue;

                    // Поселенец перестает занимать тайл, который занимал
                    if (settler.OccupiedTile != null)
                    {
                        settler.OccupiedTile.OccupiedBy = null;
                        settler.OccupiedTile = null;
                    }

                    checkTile.OccupiedBy = settler;
                    settler.OccupiedTile = checkTile;

                    settler.SetLabor(new MoveToLabor(checkTile));

                    break;
                }
            }
        }

        public void AttackCreatureWithSelectedSettlers(CreatureCmp targetCreature)
        {
            if (targetCreature == null)
                return;

            if (targetCreature.Movement == null)
                return;

            ShowPickSprite(targetCreature.Movement.CurrentTile, Color.OrangeRed);

            foreach (var settler in GetSelectedSettlers())
            {
                if (settler.OccupiedTile != null)
                {
                    settler.OccupiedTile.OccupiedBy = null;
                    settler.OccupiedTile = null;
                }

                settler.SetLabor(new AttackLabor(targetCreature));
            }
        }

        private IEnumerable<Tile> GetUnoccupiedTilesNearOf(Tile baseTile)
        {
            HashSet<Tile> tilesToCheck = new HashSet<Tile>();
            HashSet<Tile> checkedTiles = new HashSet<Tile>();
            HashSet<Tile> tilesToRemove = new HashSet<Tile>();

            tilesToCheck.Add(baseTile);

            while (true)
            {
                tilesToRemove.Clear();

                if (tilesToCheck.Count == 0)
                    yield break;

                foreach (Tile tile in tilesToCheck)
                {
                    if (tile.IsWalkable && tile.OccupiedBy == null)
                    {
                        yield return tile;
                    }

                    tilesToRemove.Add(tile);
                }

                foreach (Tile tile in tilesToRemove)
                {
                    checkedTiles.Add(tile);
                    tilesToCheck.Remove(tile);
                }

                foreach (Tile tile in tilesToRemove)
                {
                    if (tile.TopTile?.Room != null && tilesToCheck.Contains(tile.TopTile) == false
                        && checkedTiles.Contains(tile.TopTile) == false)
                    {
                        tilesToCheck.Add(tile.TopTile);
                    }

                    if (tile.LeftTile?.Room != null && tilesToCheck.Contains(tile.LeftTile) == false
                       && checkedTiles.Contains(tile.LeftTile) == false)
                    {
                        tilesToCheck.Add(tile.LeftTile);
                    }

                    if (tile.BottomTile?.Room != null && tilesToCheck.Contains(tile.BottomTile) == false
                        && checkedTiles.Contains(tile.BottomTile) == false)
                    {
                        tilesToCheck.Add(tile.BottomTile);
                    }

                    if (tile.RightTile?.Room != null && tilesToCheck.Contains(tile.RightTile) == false
                        && checkedTiles.Contains(tile.RightTile) == false)
                    {
                        tilesToCheck.Add(tile.RightTile);
                    }
                }
            }
        }

        private void DoLaborAction(MyAction action)
        {
            if (action == MyAction.None)
            {
                if (MInput.Mouse.PressedRightButton && AnySelectedSettler())
                {
                    GameplayScene.UIRootNodeScript.OpenUnitCommandUI(MInput.Mouse.X, MInput.Mouse.Y, GameplayScene.MouseTile);
                }
            }

            if (MInput.Mouse.PressedLeftButton)
            {
                if (GameplayScene.UIRootNodeScript.IsUnitCommandUIOpened())
                {
                    GameplayScene.UIRootNodeScript.CloseUnitCommandUI();
                    firstSelectedTile = null;
                    return;
                }

                firstSelectedTile = GameplayScene.MouseTile;
            }

            if (firstSelectedTile != null && MInput.Mouse.CheckLeftButton)
            {
                SelectRect(firstSelectedTile, GameplayScene.MouseTile);
            }

            if (firstSelectedTile != null && MInput.Mouse.ReleasedLeftButton)
            {
                selectedRectangle = Rectangle.Empty;

                Tile[,] tiles = SelectTiles(firstSelectedTile, GameplayScene.MouseTile);

                if (action == MyAction.None)
                {
                    SelectInArea(tiles);
                }
                else
                {
                    ApplyAreaAction(action, tiles);
                }
            }
        }

        private void SelectInArea(Tile[,] tiles)
        {
            GameplayScene.UIRootNodeScript.CloseEntityPanel();
            selectedSelectable = null;

            if (IsOnlyOneTileWasSelected(tiles))
            {
                SelectNext(tiles[0, 0]);
            }
            else
            {
                HashSet<Tile> selectedTilesSet = new HashSet<Tile>();

                for (int x = 0; x < tiles.GetLength(0); x++)
                {
                    for (int y = 0; y < tiles.GetLength(1); y++)
                    {
                        selectedTilesSet.Add(tiles[x, y]);
                    }
                }

                if (MInput.Keyboard.Check(Microsoft.Xna.Framework.Input.Keys.LeftShift) == false)
                {
                    UnselectAllSettlers();
                }

                foreach (var settler in GameplayScene.Instance.CreatureLayer.Entities
                    .Where(x => x.Has<SettlerCmp>())
                    .Select(x => x.Get<SettlerCmp>()))
                {
                    if (settler.IsDead)
                        continue;

                    if (settler.IsHidden)
                        continue;

                    if (selectedTilesSet.Contains(settler.Movement.CurrentTile))
                    {
                        settler.IsSelected = true;
                    }
                }
            }
        }

        // Changes the world for a finished drag. Reads no input.
        private void ApplyAreaAction(MyAction action, Tile[,] tiles)
        {
            switch (action)
            {
                case MyAction.Gather:
                    for (int x = 0; x < tiles.GetLength(0); x++)
                    {
                        for (int y = 0; y < tiles.GetLength(1); y++)
                        {
                            Tile tile = tiles[x, y];

                            if (tile.Entity != null)
                            {
                                DepositCmp deposit = tile.Entity.Get<DepositCmp>();
                                if (deposit != null && deposit.IsMarkedToObtain == false &&
                                    deposit.BuildingTemplate.Deposit.RequiredToolType == ToolType.None)
                                {
                                    deposit.IsMarkedToObtain = true;
                                }
                            }
                        }
                    }
                    break;
                case MyAction.Slaughter:
                    {
                        List<Tile> selectedTiles = new List<Tile>();

                        for (int x = 0; x < tiles.GetLength(0); x++)
                        {
                            for (int y = 0; y < tiles.GetLength(1); y++)
                            {
                                Tile tile = tiles[x, y];

                                selectedTiles.Add(tile);
                            }
                        }

                        foreach (var creature in GameplayScene.Instance.CreatureLayer.Entities)
                        {
                            AnimalCmp animal = creature.Get<AnimalCmp>();
                            if (animal != null && animal.IsDomesticated)
                            {
                                Tile animalTile = animal.Movement.CurrentTile;
                                if(selectedTiles.Contains(animalTile))
                                {
                                    animal.Slaughter = true;
                                }
                            }
                        }
                    }
                    break;
                case MyAction.Hunt:
                    {
                        List<Tile> selectedTiles = new List<Tile>();

                        for (int x = 0; x < tiles.GetLength(0); x++)
                        {
                            for (int y = 0; y < tiles.GetLength(1); y++)
                            {
                                Tile tile = tiles[x, y];

                                selectedTiles.Add(tile);
                            }
                        }

                        foreach (var creature in GameplayScene.Instance.CreatureLayer.Entities)
                        {
                            AnimalCmp animal = creature.Get<AnimalCmp>();
                            if (animal != null && animal.IsDomesticated == false)
                            {
                                Tile animalTile = animal.Movement.CurrentTile;
                                if (selectedTiles.Contains(animalTile))
                                {
                                    animal.Hunt = true;
                                }
                            }
                        }
                    }
                    break;
                case MyAction.Mine:
                    for (int x = 0; x < tiles.GetLength(0); x++)
                    {
                        for (int y = 0; y < tiles.GetLength(1); y++)
                        {
                            Tile tile = tiles[x, y];

                            if (tile.Entity != null)
                            {
                                DepositCmp deposit = tile.Entity.Get<DepositCmp>();
                                if (deposit != null && deposit.IsMarkedToObtain == false &&
                                    deposit.BuildingTemplate.Deposit.RequiredToolType == ToolType.Pick)
                                {
                                    deposit.IsMarkedToObtain = true;
                                }
                            }
                        }
                    }
                    break;
                case MyAction.ChopCompletely:
                    for (int x = 0; x < tiles.GetLength(0); x++)
                    {
                        for (int y = 0; y < tiles.GetLength(1); y++)
                        {
                            Tile tile = tiles[x, y];

                            if(tile.Entity != null)
                            {
                                FarmPlot wildFarmPlot = tile.Entity.GetCompletedBuilding<FarmPlot>();
                                if(wildFarmPlot != null &&wildFarmPlot.PlantData.ToolType == ToolType.Woodcutting)
                                {
                                    wildFarmPlot.Chop = true;
                                }
                            }
                        }
                    }
                    break;
                case MyAction.CutCompletely:
                    for (int x = 0; x < tiles.GetLength(0); x++)
                    {
                        for (int y = 0; y < tiles.GetLength(1); y++)
                        {
                            Tile tile = tiles[x, y];

                            if (tile.Entity != null)
                            {
                                FarmPlot wildFarmPlot = tile.Entity.GetCompletedBuilding<FarmPlot>();
                                if (wildFarmPlot != null &&wildFarmPlot.PlantData.ToolType == ToolType.Harvesting)
                                {
                                    wildFarmPlot.Chop = true;
                                }
                            }
                        }
                    }
                    break;
                case MyAction.Cut:
                    for (int x = 0; x < tiles.GetLength(0); x++)
                    {
                        for (int y = 0; y < tiles.GetLength(1); y++)
                        {
                            Tile tile = tiles[x, y];

                            if (tile.Entity != null)
                            {
                                FarmPlot wildFarmPlot = tile.Entity.GetCompletedBuilding<FarmPlot>();
                                if (wildFarmPlot != null &&wildFarmPlot.PlantData.ToolType == ToolType.Harvesting)
                                {
                                    wildFarmPlot.Harvest = true;
                                }
                            }
                        }
                    }
                    break;
                case MyAction.Chop:
                    for (int x = 0; x < tiles.GetLength(0); x++)
                    {
                        for (int y = 0; y < tiles.GetLength(1); y++)
                        {
                            Tile tile = tiles[x, y];

                            if (tile.Entity != null)
                            {
                                FarmPlot wildFarmPlot = tile.Entity.GetCompletedBuilding<FarmPlot>();
                                if (wildFarmPlot != null &&wildFarmPlot.PlantData.ToolType == ToolType.Woodcutting)
                                {
                                    wildFarmPlot.Harvest = true;
                                }
                            }
                        }
                    }
                    break;
                case MyAction.CopySettings:
                    BuildingTemplate copiedBuildingTemplate = Engine.Instance.Buildings[BuildingSaveDataForCopy.BuildingTemplateName];

                    // Коллекция во избежание повторного вставления копированных данных
                    List<BuildingCmp> wasPastedBuildings = new List<BuildingCmp>();

                    for (int x = 0; x < tiles.GetLength(0); x++)
                    {
                        for (int y = 0; y < tiles.GetLength(1); y++)
                        {
                            Tile tile = tiles[x, y];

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

                                                farmPlot.Irrigate = BuildingSaveDataForCopy.Irrigate;
                                                farmPlot.Fertilize = BuildingSaveDataForCopy.Fertilize;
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

                                                foreach(var kvp in BuildingSaveDataForCopy.AnimalsFilters)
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

                                                foreach (var kvp in BuildingSaveDataForCopy.StorageFilters)
                                                {
                                                    if (ItemDatabase.GetItemById(kvp.Key) != null)
                                                    {
                                                        storage.SetItemFilter(ItemDatabase.GetItemById(kvp.Key), kvp.Value);
                                                    }
                                                }

                                                storage.SetAllowanceMode(BuildingSaveDataForCopy.AllowanceMode);
                                                storage.CurrentCapacity = BuildingSaveDataForCopy.StorageCapacity;
                                                storage.SetPriority(BuildingSaveDataForCopy.StoragePriority);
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

                                                foreach (var kvp in BuildingSaveDataForCopy.CraftingRecipesToCraft)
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
                    }
                    break;
                case MyAction.Cancel:
                    for (int x = 0; x < tiles.GetLength(0); x++)
                    {
                        for (int y = 0; y < tiles.GetLength(1); y++)
                        {
                            Tile tile = tiles[x, y];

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
                    }
                    break;
                case MyAction.Destruct:
                    DestructFilters.MarkForDestruction(tiles, GameplayScene.Instance.ProgressTree);
                    break;
            }
        }

        private bool IsOnlyOneTileWasSelected(Tile[,] tiles)
        {
            return tiles.GetLength(0) == 1 && tiles.GetLength(1) == 1;
        }

        private Tile lastBuildingTemplateTile;

        private void DoBuildAction()
        {
            if(CurrentBuildingTemplate != null)
            {
                if (CurrentBuildingTemplate.Rotatable)
                {
                    if (MInput.Keyboard.Pressed(Microsoft.Xna.Framework.Input.Keys.R))
                    {
                        currentBuildingDirection = currentBuildingDirection.NextEnum();

                        buildingImage.Texture = CurrentBuildingTemplate.Icons[currentBuildingDirection];

                        buildingGroundPatternMatrix = Utils.RotateMatrix(CurrentBuildingTemplate.GroundPattern, currentBuildingDirection);
                    }
                }

                Tile buildingTemplateTile = GetBoundedBuildingTemplateTile();

                if (MInput.Mouse.CheckLeftButton && lastBuildingTemplateTile != buildingTemplateTile)
                {
                    lastBuildingTemplateTile = buildingTemplateTile;

                    int x = buildingTemplateTile.X;
                    int y = buildingTemplateTile.Y;

                    Entity entity = GameplayScene.WorldManager.TryToBuild(CurrentBuildingTemplate, x, y, currentBuildingDirection);
                    if (entity != null)
                    {
                        ResourceManager.BuildingSoundEffect.Play();
                    }
                }

                if (MInput.Mouse.ReleasedLeftButton)
                {
                    lastBuildingTemplateTile = null;
                }
            }
            else if(MInput.Mouse.PressedLeftButton)
            {
                SetMyAction(MyAction.None, null);
                lastBuildingTemplateTile = null;
            }
        }

        private Queue<SelectableCmp> TryToFillSelectablesQueue(Tile tile, Queue<SelectableCmp> queue)
        {
            queue.Clear();

            foreach (var creatureSelectable in GetCreature((int)GameplayScene.MouseWorldPosition.X, (int)GameplayScene.MouseWorldPosition.Y))
            {
                queue.Enqueue(creatureSelectable);
            }

            Inventory pile = tile.World.TileItems.GetPile(tile);

            if (pile?.TotalItemsCount > 0)
            {
                queue.Enqueue(new TileInventorySelectable(tile, pile));
            }

            SelectableCmp entitySelectable = tile.Entity?.Get<SelectableCmp>();
            if(entitySelectable != null)
            {
                queue.Enqueue(entitySelectable);
            }

            foreach (ITileLayer layer in TileLayers.All)
            {
                if (layer.GetTemplate(tile) != null)
                {
                    queue.Enqueue(new TileLayerSelectable(tile, layer));
                }
            }

            return queue;
        }

        public IEnumerable<SelectableCmp> GetCreature(int mouseX, int mouseY)
        {
            foreach (Entity entity in GameplayScene.Instance.CreatureLayer.Entities)
            {
                CreatureCmp creature = entity.Get<CreatureCmp>();

                if (creature.IsHidden)
                    continue;

                if (creature.IsDead)
                    continue;

                SelectableCmp selectable = creature.Entity.Get<SelectableCmp>();
                if (selectable.Intersects(mouseX, mouseY))
                {
                    yield return selectable;
                }
            }
        }

        private Tile[,] SelectTiles(Tile firstTile, Tile lastTile)
        {
            int firstX = firstTile.X;
            int firstY = firstTile.Y;

            int lastX = lastTile.X;
            int lastY = lastTile.Y;

            if (firstX > lastX)
                MathUtils.Replace(ref firstX, ref lastX);

            if (firstY > lastY)
                MathUtils.Replace(ref firstY, ref lastY);

            Tile[,] tiles = new Tile[(lastX + 1) - firstX, (lastY + 1) - firstY];

            for (int x = firstX; x < lastX + 1; x++)
            {
                for (int y = firstY; y < lastY + 1; y++)
                {
                    tiles[x - firstX, y - firstY] = GameplayScene.Instance.World.GetTileAt(x, y);
                }
            }

            return tiles;
        }

        private void SelectRect(Tile firstTile, Tile lastTile)
        {
            int firstX = firstTile.X;
            int firstY = firstTile.Y;

            int lastX = lastTile.X;
            int lastY = lastTile.Y;

            if (firstX > lastX)
                MathUtils.Replace(ref firstX, ref lastX);

            if (firstY > lastY)
                MathUtils.Replace(ref firstY, ref lastY);

            int width = lastX - firstX + 1;
            int height = lastY - firstY + 1;

            selectedRectangle.X = firstX * Engine.TILE_SIZE;
            selectedRectangle.Y = firstY * Engine.TILE_SIZE;
            selectedRectangle.Width = width * Engine.TILE_SIZE;
            selectedRectangle.Height = height * Engine.TILE_SIZE;
        }

        public Entity GetSelectedEntity()
        {
            return selectedSelectable?.Entity;
        }
    }
}
