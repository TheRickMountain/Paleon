namespace Technolithic
{
    public sealed record UnlockTechnologyCommand(Technology Technology) : IPlayerCommand
    {
        public bool Execute()
        {
            ProgressTree progressTree = GameplayScene.Instance.ProgressTree;

            if (progressTree.CurrentExp < Technology.RequiredXP
                || progressTree.TechnologiesStates[Technology] != TechnologyState.ReadyToUnlock)
            {
                return false;
            }

            progressTree.UnlockTechnology(Technology);
            return true;
        }
    }

    // The nomads that came this time join the settlement.
    public sealed record AcceptNomadsCommand : IPlayerCommand
    {
        public bool Execute()
        {
            GameplayScene.Instance.NomadsManager.Spawn();
            return true;
        }
    }

    public sealed record DeclineNomadsCommand : IPlayerCommand
    {
        public bool Execute()
        {
            GameplayScene.Instance.NomadsManager.Reset();
            return true;
        }
    }
}
