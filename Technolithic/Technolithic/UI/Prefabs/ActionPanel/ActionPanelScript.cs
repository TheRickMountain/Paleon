using Microsoft.Xna.Framework.Input;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Technolithic
{
    public class ActionPanelScript : MScript
    {
        private BigButton lastSelectedAction;

        private Dictionary<MyAction, BigButton> actionsButtons;
        private Dictionary<BigButton, MyAction> buttonsActions;

        // While the urgency action is active its level buttons take the place of the other actions
        private readonly List<BigButton> levelButtons = new List<BigButton>();
        private BigButton backButton;
        private readonly HashSet<BigButton> hiddenForLevels = new HashSet<BigButton>();
        private bool areLevelsShown;

        public ActionPanelScript() : base(true)
        {

        }

        public override void Awake()
        {
        }

        public override void Begin()
        {
            actionsButtons = new Dictionary<MyAction, BigButton>();
            buttonsActions = new Dictionary<BigButton, MyAction>();

            CreateActionButton(MyAction.Gather, ResourceManager.GatherIcon, Localization.GetLocalizedText("gather"),
                true, Keys.G);
            CreateActionButton(MyAction.Mine, ResourceManager.MineIcon, Localization.GetLocalizedText("mine"),
                false, Keys.M);
            CreateActionButton(MyAction.Chop, ResourceManager.ChopIcon, Localization.GetLocalizedText("сhop_automatically") + "\n" +
                "/c[#919090]" + Localization.GetLocalizedText("сhop_automatically_description") + "/cd",
                false, Keys.N);
            CreateActionButton(MyAction.Cut, ResourceManager.CutIcon, Localization.GetLocalizedText("cut_automatically") + "\n" +
                "/c[#919090]" + Localization.GetLocalizedText("сut_automatically_description") + "/cd",
                true, Keys.B);
            CreateActionButton(MyAction.ChopCompletely, ResourceManager.ChopCompletelyIcon, Localization.GetLocalizedText("chop_now"),
                false, Keys.Y);
            CreateActionButton(MyAction.CutCompletely, ResourceManager.CutCompletelyIcon, Localization.GetLocalizedText("cut_now"),
                true, Keys.F);
            CreateActionButton(MyAction.Hunt, ResourceManager.HuntIcon, Localization.GetLocalizedText("hunt"),
                true, Keys.H);
            CreateActionButton(MyAction.Slaughter, ResourceManager.SlaughterIcon, Localization.GetLocalizedText("slaughter"),
                false, Keys.V);
            CreateActionButton(MyAction.Cancel, TextureBank.UITexture.GetSubtexture(48, 0, 16, 16), Localization.GetLocalizedText("cancel"),
                true, Keys.C);
            CreateActionButton(MyAction.Destruct, ResourceManager.DestructIcon, Localization.GetLocalizedText("destruct"),
                true, Keys.X);
            CreateActionButton(MyAction.Priority, ResourceManager.GetTexture("urgency_icon"), Localization.GetLocalizedText("urgency"),
                true, Keys.U);
            AddDataTooltip(MyAction.Priority, "urgency");

            CreateLevelButtons();

            GameplayScene.WorldManager.SetMyAction(MyAction.None, null);

            GameplayScene.Instance.ProgressTree.TechnologyUnlocked += UpdateButtons;

            foreach(var kvp in GameplayScene.Instance.ProgressTree.UnlockedActions)
            {
                if(kvp.Value)
                {
                    actionsButtons[kvp.Key].Active = true;
                }
            }

            ArrangeButtons();
        }

        private void CreateActionButton(MyAction myAction, MyTexture icon, string actionName, bool active, Keys hotkey)
        {
            BigButton actionButton = new BigButton(ParentNode.Scene, icon, false, true);
            actionButton.GetComponent<ButtonScript>().AddOnClickedCallback(SetAction);
            actionButton.X = buttonsActions.Count * (actionButton.Width + 5);
            actionButton.Active = active;
            actionButton.Tooltips = $"[{hotkey}] " + actionName;
            actionButton.SetMetadata("hotkey", hotkey);

            ParentNode.AddChildNode(actionButton);

            actionsButtons.Add(myAction, actionButton);
            buttonsActions.Add(actionButton, myAction);
        }

        // The hotkey and the action name stay on top, the blocks from tooltips.json go below
        private void AddDataTooltip(MyAction myAction, string tooltipName)
        {
            BigButton button = actionsButtons[myAction];
            button.Tooltip = new Tooltip()
                .AddText(button.Tooltips)
                .AddRange(TooltipDatabase.CreateBlocks(tooltipName));
        }

        private void CreateLevelButtons()
        {
            backButton = new BigButton(ParentNode.Scene, ResourceManager.GetTexture("back_icon"), false);
            backButton.GetComponent<ButtonScript>().AddOnClickedCallback((value, script) =>
                GameplayScene.WorldManager.SetMyAction(MyAction.None, null));
            backButton.Tooltips = Localization.GetLocalizedText("back");
            backButton.Active = false;

            ParentNode.AddChildNode(backButton);

            for (int level = InventoryPriority.MinLevel; level <= InventoryPriority.MaxLevel; level++)
            {
                BigButton levelButton = new BigButton(ParentNode.Scene, PriorityTool.GetIcon(level), false);
                levelButton.GetComponent<ButtonScript>().AddOnClickedCallback(OnLevelButtonPressed);
                levelButton.Tooltips = $"[{level}] {Localization.GetLocalizedText("urgency")} {level}";
                levelButton.SetMetadata("level", level);
                levelButton.Active = false;
                SetIconColor(levelButton, PriorityTool.GetColor(level));

                ParentNode.AddChildNode(levelButton);

                levelButtons.Add(levelButton);
            }
        }

        public override void Update(int mouseX, int mouseY)
        {
            if(ParentNode.Intersects(mouseX, mouseY))
            {
                GameplayScene.MouseOnUI = true;
            }

            bool isUrgencyActive = GameplayScene.WorldManager.CurrentAction == MyAction.Priority;

            if (isUrgencyActive != areLevelsShown)
                ShowLevels(isUrgencyActive);

            foreach(var kvp in buttonsActions)
            {
                BigButton button = kvp.Key;

                if(button.Active == false && hiddenForLevels.Contains(button) == false)
                {
                    continue;
                }

                Keys key = button.GetMetadata<Keys>("hotkey");
                if (MInput.Keyboard.Pressed(key))
                {
                    SetAction(false, button.ButtonScript);
                }
            }

            if (areLevelsShown)
            {
                for (int level = InventoryPriority.MinLevel; level <= InventoryPriority.MaxLevel; level++)
                {
                    if (MInput.Keyboard.Pressed(Keys.D0 + level))
                        SelectLevel(level);
                }
            }
        }

        public void UnselectAll()
        {
            if (lastSelectedAction != null)
            {
                lastSelectedAction.GetComponent<ButtonScript>().IsSelected = false;
                lastSelectedAction = null;
            }
        }

        private void SetAction(bool value, ButtonScript buttonScript)
        {
            BigButton pressedButton = (BigButton)buttonScript.ParentNode;
            MyAction selectedAction = buttonsActions[pressedButton];

            // Pressing the urgency button again leaves it, like pressing Escape
            if (selectedAction == MyAction.Priority && GameplayScene.WorldManager.CurrentAction == MyAction.Priority)
            {
                GameplayScene.WorldManager.SetMyAction(MyAction.None, null);
                return;
            }

            if(lastSelectedAction != null)
            {
                lastSelectedAction.GetComponent<ButtonScript>().IsSelected = false;
            }

            lastSelectedAction = pressedButton;
            lastSelectedAction.GetComponent<ButtonScript>().IsSelected = true;

            pressedButton.GetChildByName("ExclamationMark").Active = false;

            MImageUI buttonIcon = (MImageUI)pressedButton.GetChildByName("Icon");
            GameplayScene.WorldManager.SetMyAction(selectedAction, buttonIcon.GetComponent<MImageCmp>().Texture);
        }

        private void OnLevelButtonPressed(bool value, ButtonScript buttonScript)
        {
            SelectLevel(buttonScript.ParentNode.GetMetadata<int>("level"));
        }

        private void SelectLevel(int level)
        {
            PriorityTool.SelectedLevel = level;

            foreach (BigButton levelButton in levelButtons)
                levelButton.GetComponent<ButtonScript>().IsSelected = levelButton.GetMetadata<int>("level") == level;

            GameplayScene.WorldManager.SetActionIcon(PriorityTool.GetIcon(level), PriorityTool.GetColor(level));
        }

        private void ShowLevels(bool show)
        {
            areLevelsShown = show;

            if (show)
            {
                foreach (BigButton button in buttonsActions.Keys)
                {
                    if (button.Active)
                    {
                        button.Active = false;
                        hiddenForLevels.Add(button);
                    }
                }

                SelectLevel(PriorityTool.SelectedLevel);
            }
            else
            {
                foreach (BigButton button in hiddenForLevels)
                    button.Active = true;

                hiddenForLevels.Clear();
            }

            backButton.Active = show;

            foreach (BigButton levelButton in levelButtons)
                levelButton.Active = show;

            ArrangeButtons();
        }

        public void ArrangeButtons()
        {
            List<BigButton> shown = buttonsActions.Keys.Where(button => button.Active).ToList();

            if (areLevelsShown)
            {
                shown.Add(backButton);
                shown.AddRange(levelButtons);
            }

            int count = 0;
            foreach (BigButton button in shown)
            {
                button.X = count * (button.Width + 5);
                count++;
            }

            int buttonWidth = buttonsActions.ElementAt(0).Key.Width;
            int totalWidth = count * buttonWidth + count * 5;
            ParentNode.X = Engine.Width - totalWidth;
            ParentNode.Y = Engine.Height - buttonsActions.ElementAt(0).Key.Height - 5;
        }

        private void UpdateButtons(Technology technology)
        {
            if (technology.UnlockedActions != null)
            {
                bool actionWasUnlocked = false;

                foreach (var myAction in technology.UnlockedActions)
                {
                    BigButton button = actionsButtons[myAction];

                    if (areLevelsShown)
                        hiddenForLevels.Add(button);
                    else
                        button.Active = true;

                    button.GetChildByName("ExclamationMark").Active = true;
                    actionWasUnlocked = true;
                }

                if (actionWasUnlocked)
                    ArrangeButtons();
            }
        }

        private static void SetIconColor(BigButton button, Microsoft.Xna.Framework.Color color)
        {
            button.GetChildByName("Icon").GetComponent<MImageCmp>().Color = color;
        }
    }
}
