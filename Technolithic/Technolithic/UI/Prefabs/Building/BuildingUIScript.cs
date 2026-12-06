using System.Collections.Generic;
using Microsoft.Xna.Framework.Input;

namespace Technolithic
{
    public class BuildingUIScript : MScript
    {
        private Dictionary<Item, MNode> fuelNodes;
        private Dictionary<MNode, Item> nodesFuels;

        private BuildingCmp selectedBuilding;
        private ConstructionSiteCmp selectedConstructionSite;
        private MyPanelUI panel;

        private BuildingTemplate SelectedTemplate => selectedConstructionSite != null
            ? selectedConstructionSite.BuildingTemplate
            : selectedBuilding.BuildingTemplate;

        private BigButton cancelButton;
        private BigButton destructButton;
        private BigButton cutChopButton;
        private BigButton cutChopCompletelyButton;
        private BigButton cloneButton;
        private BigButton irrigateButton;
        private BigButton fertilizeButton;
        private BigButton copySettingsButton;
        private BigButton gatherButton;
        private BigButton mineButton;
        private BigButton priorityButton;
        private BigButton cleanUpManureButton;
        private BigButton autoMineSpawnedDepositsButton;
        private BigButton tradeButton;
        private MTextButtonUI returnHomeButton;

        private Dictionary<Tab, MNode> tabNodes = new Dictionary<Tab, MNode>();

        private RichTextUI infoText;

        public BuildingUIScript() : base(true)
        {
            fuelNodes = new Dictionary<Item, MNode>();
            nodesFuels = new Dictionary<MNode, Item>();
        }

        public override void Awake()
        {
        }

        public override void Begin()
        {
            panel = (MyPanelUI)ParentNode;

            cancelButton = new BigButton(ParentNode.Scene, ResourceManager.CancelIcon, true);
            cancelButton.GetComponent<ButtonScript>().AddOnClickedCallback(CancelBuilding);
            cancelButton.Tooltips = Localization.GetLocalizedText("cancel");

            destructButton = new BigButton(ParentNode.Scene, ResourceManager.DestructIcon, true);
            destructButton.GetComponent<ButtonScript>().AddOnClickedCallback(DestructBuilding);
            destructButton.Tooltips = Localization.GetLocalizedText("destruct");

            cutChopButton = new BigButton(ParentNode.Scene, RenderManager.Pixel, true);
            cutChopButton.GetComponent<ButtonScript>().AddOnClickedCallback(HarvestBuilding);

            cutChopCompletelyButton = new BigButton(ParentNode.Scene, RenderManager.Pixel, true);
            cutChopCompletelyButton.GetComponent<ButtonScript>().AddOnClickedCallback(ChopBuilding);

            cloneButton = new BigButton(ParentNode.Scene, ResourceManager.PipetteIcon, false);
            cloneButton.Tooltips = Localization.GetLocalizedText("clone") + " [Q]";
            cloneButton.GetComponent<ButtonScript>().AddOnClickedCallback(CloneBuilding);

            irrigateButton = new BigButton(ParentNode.Scene, ResourceManager.IrrigationIcon, true);
            irrigateButton.GetComponent<ButtonScript>().AddOnClickedCallback(IrrigateBuilding);
            irrigateButton.Tooltips = Localization.GetLocalizedText("irrigate");

            fertilizeButton = new BigButton(ParentNode.Scene, ResourceManager.FertilizeIcon, true);
            fertilizeButton.GetComponent<ButtonScript>().AddOnClickedCallback(FertilizeBuilding);
            fertilizeButton.Tooltips = Localization.GetLocalizedText("fertilize");

            copySettingsButton = new BigButton(ParentNode.Scene, ResourceManager.CopyIcon, false);
            copySettingsButton.GetComponent<ButtonScript>().AddOnClickedCallback(OnCopySettingsButtonPressedCallback);
            copySettingsButton.Tooltips = Localization.GetLocalizedText("copy_settings");

            mineButton = new BigButton(ParentNode.Scene, ResourceManager.MineIcon, true);
            mineButton.GetComponent<ButtonScript>().AddOnClickedCallback(OnMineButtonPressedCallback);
            mineButton.Tooltips = Localization.GetLocalizedText("mine");

            cleanUpManureButton = new BigButton(ParentNode.Scene, ItemDatabase.GetItemByName("manure").Icon, true);
            cleanUpManureButton.GetComponent<ButtonScript>().AddOnClickedCallback(OnCleanUpManureButtonPressedCallback);
            cleanUpManureButton.Tooltips = Localization.GetLocalizedText("clean_up_manure");

            autoMineSpawnedDepositsButton = new BigButton(ParentNode.Scene, ResourceManager.GetTexture("ui").GetSubtexture(240, 0, 16, 16), true, false);
            autoMineSpawnedDepositsButton.GetComponent<ButtonScript>().AddOnClickedCallback(OnAutoMineSpawnedDepositsButtonPressedCallback);
            autoMineSpawnedDepositsButton.Tooltips = Localization.GetLocalizedText("automatically_mine_spawned_deposits");

            tradeButton = new BigButton(ParentNode.Scene, ResourceManager.TradingIcon, false);
            tradeButton.Tooltips = Localization.GetLocalizedText("trade");
            tradeButton.GetComponent<ButtonScript>().AddOnClickedCallback(OnTradeButtonPressed);

            priorityButton = new BigButton(ParentNode.Scene, ResourceManager.PriorityIcon, false, false);
            priorityButton.GetComponent<ButtonScript>().AddOnClickedCallback(OnPriorityButtonPressedCallback);
            priorityButton.Tooltips = Localization.GetLocalizedText("priority");

            returnHomeButton = new MTextButtonUI(ParentNode.Scene);
            returnHomeButton.GetComponent<ButtonScript>().AddOnClickedCallback(OnReturnHomeButtonPressedCallback);
            returnHomeButton.Width = ParentNode.Width - 16;
            returnHomeButton.Height = 48;
            returnHomeButton.Name = "ReturnHomeButton";
            (returnHomeButton.GetChildByName("Text") as MyText).Text = Localization.GetLocalizedText("return_to_the_future");
            returnHomeButton.CenterText();

            gatherButton = new BigButton(ParentNode.Scene, ResourceManager.GatherIcon, true);
            gatherButton.GetComponent<ButtonScript>().AddOnClickedCallback(OnGatherButtonPressedCallback);
            gatherButton.Tooltips = Localization.GetLocalizedText("gather");

            ParentNode.GetChildByName("StatsTab").GetComponent<ButtonScript>().AddOnClickedCallback(SetTab);
            ParentNode.GetChildByName("InventoryTab").GetComponent<ButtonScript>().AddOnClickedCallback(SetTab);
            ParentNode.GetChildByName("FuelTab").GetComponent<ButtonScript>().AddOnClickedCallback(SetTab);

            tabNodes.Add((Tab)ParentNode.GetChildByName("StatsTab"), ParentNode.GetChildByName("StatsListView"));
            tabNodes.Add((Tab)ParentNode.GetChildByName("InventoryTab"), ParentNode.GetChildByName("InventoryListView"));
            tabNodes.Add((Tab)ParentNode.GetChildByName("FuelTab"), ParentNode.GetChildByName("FuelListView"));

            infoText = new RichTextUI(ParentNode.Scene);
        }

        public override void Update(int mouseX, int mouseY)
        {
            if(panel.Intersects(mouseX, mouseY))
            {
                GameplayScene.MouseOnUI = true;   
            }

            if (MInput.Keyboard.Pressed(Keys.Q) && BuildingPipette.CanPick(SelectedTemplate, GameplayScene.Instance.ProgressTree))
            {
                CloneBuilding(true, null);
            }
        }

        public void SetConstructionSite(ConstructionSiteCmp constructionSite)
        {
            selectedBuilding = null;
            selectedConstructionSite = constructionSite;

            selectedConstructionSite.OnCanceledCallback += OnConstructionSiteCanceled;
            selectedConstructionSite.OnCompletedCallback += OnConstructionSiteCompleted;

            ((RichTextUI)panel.GetChildByName("Label")).Text = constructionSite.BuildingTemplate.Name;

            UpdateStatsListView(constructionSite.GetInformation());

            (ParentNode.GetChildByName("InventoryListView") as InventoryListViewUI).SetInventory(constructionSite.Inventory);

            ParentNode.GetChildByName("FuelTab").Active = false;

            SetTab(true, ParentNode.GetChildByName("StatsTab").GetComponent<ButtonScript>());

            UpdateButtons();
        }

        public void SetBuilding(BuildingCmp building)
        {
            selectedConstructionSite = null;
            selectedBuilding = building;

            selectedBuilding.OnBuildingDestructedCallback += OnBuildingDestructed;

            ((RichTextUI)panel.GetChildByName("Label")).Text = building.BuildingTemplate.Name;

            UpdateStatsListView(building.GetInformation());

            (ParentNode.GetChildByName("InventoryListView") as InventoryListViewUI).SetInventory(selectedBuilding.Inventory);

            if (building.BuildingTemplate.FuelConsumer != null)
            {
                ParentNode.GetChildByName("FuelTab").Active = true;

                UpdateFuelListView(building);
            }
            else
            {
                ParentNode.GetChildByName("FuelTab").Active = false;
            }

            SetTab(true, ParentNode.GetChildByName("StatsTab").GetComponent<ButtonScript>());

            UpdateButtons();
        }

        private void CloseUI()
        {
            GameplayScene.UIRootNodeScript.CloseEntityPanel();
        }

        private void OnBuildingDestructed(BuildingCmp building)
        {
            CloseUI();
        }

        private void OnConstructionSiteCanceled(ConstructionSiteCmp constructionSite)
        {
            CloseUI();
        }

        private void OnConstructionSiteCompleted(ConstructionSiteCmp constructionSite, BuildingCmp building)
        {
            CloseUI();
        }

        public void Close()
        {
            if (selectedBuilding != null)
            {
                selectedBuilding.OnBuildingDestructedCallback -= OnBuildingDestructed;
            }

            if (selectedConstructionSite != null)
            {
                selectedConstructionSite.OnCanceledCallback -= OnConstructionSiteCanceled;
                selectedConstructionSite.OnCompletedCallback -= OnConstructionSiteCompleted;
            }
        }

        public void OnCopySettingsButtonPressedCallback(bool value, ButtonScript buttonScript)
        {
            GameplayScene.PlayerTools.BuildingSaveDataForCopy = selectedBuilding.GetSaveData();
            GameplayScene.PlayerTools.SetMyAction(MyAction.CopySettings, ResourceManager.CopyIcon);
        }

        public void OnMineButtonPressedCallback(bool value, ButtonScript buttonScript)
        {
            DepositCmp depositCmp = selectedBuilding as DepositCmp;
            GameplayScene.Commands.Enqueue(new SetObtainMarkCommand(depositCmp.Entity.Id, !depositCmp.IsMarkedToObtain));
        }

        public void OnCleanUpManureButtonPressedCallback(bool value, ButtonScript buttonScript)
        {
            AnimalPenBuildingCmp animalPen = selectedBuilding as AnimalPenBuildingCmp;
            GameplayScene.Commands.Enqueue(new SetCleanManureCommand(animalPen.Entity.Id, !animalPen.IsFlaggedToCleanManure));
        }

        private void OnTradeButtonPressed(bool value, ButtonScript script)
        {
            GameplayScene.UIRootNodeScript.OpenTradingUI(selectedBuilding as TradingPostBuildingCmp);
        }

        public void OnAutoMineSpawnedDepositsButtonPressedCallback(bool value, ButtonScript buttonScript)
        {
            MineBuildingCmp mineBuilding = selectedBuilding as MineBuildingCmp;
            GameplayScene.Commands.Enqueue(new SetAutoMineCommand(mineBuilding.Entity.Id, !mineBuilding.AutoMineSpawnedDeposits));
        }

        public void OnPriorityButtonPressedCallback(bool value, ButtonScript buttonScript)
        {
            StorageBuildingCmp storage = selectedBuilding as StorageBuildingCmp;
            GameplayScene.UIRootNodeScript.OpenPriorityUI(storage);
        }

        public void OnReturnHomeButtonPressedCallback(bool value, ButtonScript buttonScript)
        {
            TimeMachine timeMachine = selectedBuilding as TimeMachine;
            GameplayScene.Commands.Enqueue(new ReturnHomeCommand(timeMachine.Entity.Id));
        }

        public void OnGatherButtonPressedCallback(bool value, ButtonScript buttonScript)
        {
            if (selectedBuilding is DepositCmp)
            {
                DepositCmp depositCmp = selectedBuilding as DepositCmp;
                GameplayScene.Commands.Enqueue(new SetObtainMarkCommand(depositCmp.Entity.Id, !depositCmp.IsMarkedToObtain));
            }
            else if(selectedBuilding is BeeHiveBuildingCmp)
            {
                BeeHiveBuildingCmp beeHive = selectedBuilding as BeeHiveBuildingCmp;
                GameplayScene.Commands.Enqueue(new SetBeeHiveGatherCommand(beeHive.Entity.Id, !beeHive.GatherResources));
            }
        }

        public void FertilizeBuilding(bool value, ButtonScript sender)
        {
            FarmPlot wildFarmPlot = selectedBuilding as FarmPlot;
            GameplayScene.Commands.Enqueue(new SetFertilizeCommand(wildFarmPlot.Entity.Id, !wildFarmPlot.Fertilize), UpdateButtons);
        }

        public void IrrigateBuilding(bool value, ButtonScript sender)
        {
            FarmPlot wildFarmPlot = selectedBuilding as FarmPlot;
            GameplayScene.Commands.Enqueue(new SetIrrigateCommand(wildFarmPlot.Entity.Id, !wildFarmPlot.Irrigate), UpdateButtons);
        }

        public void CloneBuilding(bool value, ButtonScript sender)
        {
            BuildingPipette.Pick(SelectedTemplate, selectedConstructionSite?.Direction ?? selectedBuilding.Direction);
        }

        public void ChopBuilding(bool value, ButtonScript sender)
        {
            FarmPlot wildFarmPlot = selectedBuilding as FarmPlot;
            GameplayScene.Commands.Enqueue(new SetChopCommand(wildFarmPlot.Entity.Id, !wildFarmPlot.Chop), UpdateButtons);
        }

        public void HarvestBuilding(bool value, ButtonScript sender)
        {
            FarmPlot wildFarmPlot = selectedBuilding as FarmPlot;
            GameplayScene.Commands.Enqueue(new SetHarvestCommand(wildFarmPlot.Entity.Id, !wildFarmPlot.Harvest), UpdateButtons);
        }

        public void CancelBuilding(bool value, ButtonScript sender)
        {
            GameplayScene.Commands.Enqueue(new CancelConstructionSiteCommand(selectedConstructionSite.Entity.Id));
            CloseUI();
        }

        public void DestructBuilding(bool value, ButtonScript sender)
        {
            GameplayScene.Commands.Enqueue(new SetDestructCommand(selectedBuilding.Entity.Id, !selectedBuilding.Destruct), UpdateButtons);
        }

        private void UpdateStatsListView(string information)
        {
            MNode listView = ParentNode.GetChildByName("StatsListView");
            ListViewUIScript listViewScript = listView.GetComponent<ListViewUIScript>();
            listViewScript.Clear();

            infoText.Text = information;
            infoText.Height = infoText.TextHeight;
            listViewScript.AddItem(infoText);
        }

        private void UpdateFuelListView(BuildingCmp buildingCmp)
        {
            MNode listView = ParentNode.GetChildByName("FuelListView");
            ListViewUIScript listViewScript = listView.GetComponent<ListViewUIScript>();
            listViewScript.Clear();

            foreach (var item in buildingCmp.BuildingTemplate.FuelConsumer.ConsumableFuel)
            {
                MNode fuelNode;

                if (!fuelNodes.ContainsKey(item))
                {
                    fuelNode = CreateFuelNode(item);
                    fuelNodes.Add(item, fuelNode);
                    nodesFuels.Add(fuelNode, item);
                }
                else
                {
                    fuelNode = fuelNodes[item];
                }

                bool allowed = buildingCmp.IsFuelAllowed(item);
                fuelNode.GetChildByName("Toggle").GetComponent<ToggleScript>().SilentCheck(allowed);

                listViewScript.AddItem(fuelNode);
            }
        }

        private void UpdateButtons()
        {
            ParentNode.RemoveChild(returnHomeButton);

            ListViewUIScript buttonsListView = ParentNode.GetChildByName("ButtonsListView").GetComponent<ListViewUIScript>();
            buttonsListView.Clear();

            if (selectedConstructionSite != null)
            {
                buttonsListView.AddItem(cancelButton);
            }
            else
            {
                if (selectedBuilding.BuildingTemplate.BuildingType == BuildingType.FarmPlot)
                {
                    FarmPlot farmPlot = selectedBuilding as FarmPlot;

                    if(farmPlot.IsWild == false)
                    {
                        ProgressTree levelSystem = GameplayScene.Instance.ProgressTree;

                        buttonsListView.AddItem(copySettingsButton);

                        if (levelSystem.IsTechnologyUnlocked(TechnologyDatabase.Irrigation))
                        {
                            irrigateButton.GetComponent<ButtonScript>().IsSelected = farmPlot.Irrigate;
                            buttonsListView.AddItem(irrigateButton);
                        }

                        if (levelSystem.IsTechnologyUnlocked(TechnologyDatabase.Fertilizing))
                        {
                            fertilizeButton.GetComponent<ButtonScript>().IsSelected = farmPlot.Fertilize;
                            buttonsListView.AddItem(fertilizeButton);
                        }
                    }

                    // *** Harvest button
                    if (farmPlot.PlantData.Fruits != null)
                    {
                        cutChopButton.GetComponent<ButtonScript>().IsDisabled = false;

                        if (farmPlot.PlantData.ToolType == ToolType.Harvesting)
                        {
                            cutChopButton.GetChildByName("Icon").GetComponent<MImageCmp>().Texture = ResourceManager.CutIcon;

                            cutChopButton.GetComponent<ButtonScript>().IsSelected = farmPlot.Harvest;

                            cutChopButton.Tooltips = Localization.GetLocalizedText("cut_automatically") + "\n" +
                "/c[#919090]" + Localization.GetLocalizedText("сut_automatically_description") + "/cd";
                        }
                        else if (farmPlot.PlantData.ToolType == ToolType.Woodcutting)
                        {
                            cutChopButton.GetChildByName("Icon").GetComponent<MImageCmp>().Texture = ResourceManager.ChopIcon;

                            if(!GameplayScene.Instance.ProgressTree.IsTechnologyUnlocked(TechnologyDatabase.StoneTools))
                            {
                                cutChopButton.GetComponent<ButtonScript>().IsDisabled = true;
                                cutChopButton.Tooltips = Localization.GetLocalizedText("сhop_automatically") + "\n" +
                "/c[#919090]" + Localization.GetLocalizedText("сhop_automatically_description") + "/cd\n" + 
                $"/c[#FFA500]{Localization.GetLocalizedText("required_technology")}:\n" +
                                    $"{TechnologyDatabase.StoneTools.Name}/cd";
                            }
                            else
                            {
                                cutChopButton.GetComponent<ButtonScript>().IsSelected = farmPlot.Harvest;
                                cutChopButton.Tooltips = Localization.GetLocalizedText("сhop_automatically") + "\n" +
                "/c[#919090]" + Localization.GetLocalizedText("сhop_automatically_description") + "/cd";
                            }
                        }

                        buttonsListView.AddItem(cutChopButton);
                    }

                    // *** Chop button
                    cutChopCompletelyButton.GetComponent<ButtonScript>().IsDisabled = false;

                    if (farmPlot.PlantData.ToolType == ToolType.Harvesting)
                    {
                        cutChopCompletelyButton.GetChildByName("Icon").GetComponent<MImageCmp>().Texture = ResourceManager.CutCompletelyIcon;

                        cutChopCompletelyButton.GetComponent<ButtonScript>().IsSelected = farmPlot.Chop;

                        cutChopCompletelyButton.Tooltips = Localization.GetLocalizedText("cut_now");
                    }
                    else if (farmPlot.PlantData.ToolType == ToolType.Woodcutting)
                    {
                        cutChopCompletelyButton.GetChildByName("Icon").GetComponent<MImageCmp>().Texture = ResourceManager.ChopCompletelyIcon;

                        if (!GameplayScene.Instance.ProgressTree.IsTechnologyUnlocked(TechnologyDatabase.StoneTools))
                        {
                            cutChopCompletelyButton.GetComponent<ButtonScript>().IsDisabled = true;
                            cutChopCompletelyButton.Tooltips = Localization.GetLocalizedText("chop_now") + $"\n/c[#FFA500]{Localization.GetLocalizedText("required_technology")}:\n" +
                                $"{TechnologyDatabase.StoneTools.Name}/cd";
                        }
                        else
                        {
                            cutChopCompletelyButton.GetComponent<ButtonScript>().IsSelected = farmPlot.Chop;
                            cutChopCompletelyButton.Tooltips = Localization.GetLocalizedText("chop_now");
                        }
                    }

                    buttonsListView.AddItem(cutChopCompletelyButton);
                }
                else if(selectedBuilding.BuildingTemplate.BuildingType == BuildingType.TimeMachine)
                {
                    returnHomeButton.X = 8;
                    returnHomeButton.Y = 48;
                    ParentNode.AddChildNode(returnHomeButton);
                }
                else if(selectedBuilding.BuildingTemplate.BuildingType == BuildingType.Stockpile)
                {
                    if (selectedBuilding.BuildingTemplate.Storage.CanCopySettings)
                    {
                        buttonsListView.AddItem(copySettingsButton);
                    }

                    buttonsListView.AddItem(priorityButton);
                }
                else if(selectedBuilding.BuildingTemplate.BuildingType == BuildingType.Deposit)
                {
                    DepositCmp depositCmp = selectedBuilding as DepositCmp;

                    if(depositCmp.BuildingTemplate.Deposit.RequiredToolType == ToolType.Pick)
                    {
                        if (!GameplayScene.Instance.ProgressTree.IsTechnologyUnlocked(TechnologyDatabase.StoneTools))
                        {
                            mineButton.GetComponent<ButtonScript>().IsDisabled = true;
                            mineButton.Tooltips = $"{Localization.GetLocalizedText("mine")}\n{Localization.GetLocalizedText("required_technology")}:\n" +
                                    $"{TechnologyDatabase.StoneTools.Name}";
                        }
                        else
                        {
                            mineButton.GetComponent<ButtonScript>().IsDisabled = false;
                            mineButton.Tooltips = $"{Localization.GetLocalizedText("mine")}";
                            mineButton.GetComponent<ButtonScript>().IsSelected = depositCmp.IsMarkedToObtain;
                        }

                        buttonsListView.AddItem(mineButton);
                    }
                    else
                    {
                        gatherButton.GetComponent<ButtonScript>().IsSelected = depositCmp.IsMarkedToObtain;
                        buttonsListView.AddItem(gatherButton);
                    }
                }
                else if(selectedBuilding.BuildingTemplate.BuildingType == BuildingType.AnimalPen)
                {
                    buttonsListView.AddItem(copySettingsButton);

                    AnimalPenBuildingCmp animalPen = selectedBuilding as AnimalPenBuildingCmp;

                    cleanUpManureButton.ButtonScript.IsSelected = animalPen.IsFlaggedToCleanManure;

                    buttonsListView.AddItem(cleanUpManureButton);
                }
                else if(selectedBuilding.BuildingTemplate.BuildingType == BuildingType.BeeHive)
                {
                    BeeHiveBuildingCmp beeHive = selectedBuilding as BeeHiveBuildingCmp;

                    gatherButton.GetComponent<ButtonScript>().IsSelected = beeHive.GatherResources;
                    buttonsListView.AddItem(gatherButton);
                }
                else if(selectedBuilding.BuildingTemplate.BuildingType == BuildingType.Crafter)
                {
                    buttonsListView.AddItem(copySettingsButton);
                }
                else if(selectedBuilding.BuildingTemplate.BuildingType == BuildingType.Mine)
                {
                    MineBuildingCmp mineBuilding = selectedBuilding as MineBuildingCmp;

                    autoMineSpawnedDepositsButton.GetComponent<ButtonScript>().IsSelected = mineBuilding.AutoMineSpawnedDeposits;
                    buttonsListView.AddItem(autoMineSpawnedDepositsButton);
                }
                else if(selectedBuilding.BuildingTemplate.BuildingType == BuildingType.TradingPost)
                {
                    buttonsListView.AddItem(tradeButton);
                }

                if(selectedBuilding.BuildingTemplate.IsDestructible)
                {
                    destructButton.GetComponent<ButtonScript>().IsSelected = selectedBuilding.Destruct;

                    if (selectedBuilding.BuildingTemplate.BuildingType == BuildingType.FarmPlot)
                    {
                        if((selectedBuilding as FarmPlot).IsWild == false)
                        {
                            buttonsListView.AddItem(destructButton);
                        }
                    }
                    else
                    {
                        buttonsListView.AddItem(destructButton);
                    }

                    destructButton.GetChildByName("Icon").GetComponent<MImageCmp>().Texture = ResourceManager.DestructIcon;
                }

            }

            if (BuildingPipette.CanPick(SelectedTemplate, GameplayScene.Instance.ProgressTree))
            {
                buttonsListView.AddItem(cloneButton);
            }
        }

        private MNode CreateFuelNode(Item item)
        {
            MNode element = new MNode(ParentNode.Scene);
            element.Tooltips = item.GetInformation();

            MToggleUI toggle = new MToggleUI(ParentNode.Scene, false);
            toggle.Name = "Toggle";
            toggle.GetComponent<ToggleScript>().AddOnValueChangedCallback(OnFuelNodeTogglePressedCallback);

            MImageUI itemIcon = new MImageUI(ParentNode.Scene);
            itemIcon.Image.Texture = item.Icon;
            itemIcon.Name = "Icon";
            itemIcon.Width = 32;
            itemIcon.Height = 32;
            itemIcon.X = toggle.Width + 5;

            MyText itemName = new MyText(ParentNode.Scene);
            itemName.Text = $"{item.Name}";
            itemName.Name = "Name";
            itemName.Width = 100;
            itemName.Height = 32;
            itemName.X = itemIcon.LocalX + itemIcon.Width + 5;

            element.Width = toggle.Width + 5 + itemIcon.Width + 5 + itemName.Width;
            element.Height = 32;

            element.AddChildNode(toggle);
            element.AddChildNode(itemIcon);
            element.AddChildNode(itemName);

            return element;
        }

        private void OnFuelNodeTogglePressedCallback(bool value, MToggleUI toggle)
        {
            Item fuel = nodesFuels[toggle.ParentNode];
            GameplayScene.Commands.Enqueue(new SetFuelFilterCommand(selectedBuilding.Entity.Id, fuel, value));
        }


        private void SetTab(bool value, ButtonScript buttonScript)
        {
            foreach (var kvp in tabNodes)
            {
                Tab tab = kvp.Key;
                MNode node = kvp.Value;

                if (tab != buttonScript.ParentNode)
                {
                    tab.Y = -tab.Height;
                    node.Active = false;
                }
                else
                {
                    tab.Y = -tab.Height + 6;
                    node.Active = true;
                }
            }
        }
    }
}
