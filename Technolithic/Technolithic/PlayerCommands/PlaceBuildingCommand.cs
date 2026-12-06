namespace Technolithic
{
    public sealed record PlaceBuildingCommand(BuildingTemplate Template, int X, int Y, Direction Direction) : IPlayerCommand
    {
        public bool Execute()
        {
            return GameplayScene.WorldManager.TryToBuild(Template, X, Y, Direction) != null;
        }
    }
}
