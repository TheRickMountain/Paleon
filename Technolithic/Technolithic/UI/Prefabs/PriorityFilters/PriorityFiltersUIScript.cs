namespace Technolithic
{
    public class PriorityFiltersUIScript : MScript
    {
        public PriorityFiltersUIScript() : base(true)
        {
        }

        public override void Awake()
        {
        }

        public override void Begin()
        {
            GetToggle("Piles").AddOnValueChangedCallback((isOn, _) => PriorityTool.ChangesPiles = isOn);
            GetToggle("Buildings").AddOnValueChangedCallback((isOn, _) => PriorityTool.ChangesBuildings = isOn);
        }

        public override void Update(int mouseX, int mouseY)
        {
            if (ParentNode.Intersects(mouseX, mouseY))
            {
                GameplayScene.MouseOnUI = true;
            }

            GetToggle("Piles").SilentCheck(PriorityTool.ChangesPiles);
            GetToggle("Buildings").SilentCheck(PriorityTool.ChangesBuildings);
        }

        private ToggleScript GetToggle(string row)
        {
            return ParentNode.GetChildByName(row).GetChildByName("Toggle").GetComponent<ToggleScript>();
        }
    }
}
