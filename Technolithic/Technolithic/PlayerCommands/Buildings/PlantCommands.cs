namespace Technolithic
{
    public sealed record SetFertilizeCommand(int PlantId, bool Fertilize) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(PlantId, out FarmPlot plant) == false)
                return false;

            plant.Fertilize = Fertilize;
            return true;
        }
    }

    public sealed record SetIrrigateCommand(int PlantId, bool Irrigate) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(PlantId, out FarmPlot plant) == false)
                return false;

            plant.Irrigate = Irrigate;
            return true;
        }
    }

    public sealed record SetHarvestCommand(int PlantId, bool Harvest) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(PlantId, out FarmPlot plant) == false)
                return false;

            plant.Harvest = Harvest;
            return true;
        }
    }

    public sealed record SetChopCommand(int PlantId, bool Chop) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(PlantId, out FarmPlot plant) == false)
                return false;

            plant.Chop = Chop;
            return true;
        }
    }
}
