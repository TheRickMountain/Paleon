namespace Technolithic
{
    public sealed record SetFertilizeCommand(FarmPlot Plant, bool Fertilize) : IPlayerCommand
    {
        public bool Execute()
        {
            Plant.Fertilize = Fertilize;
            return true;
        }
    }

    public sealed record SetIrrigateCommand(FarmPlot Plant, bool Irrigate) : IPlayerCommand
    {
        public bool Execute()
        {
            Plant.Irrigate = Irrigate;
            return true;
        }
    }

    public sealed record SetHarvestCommand(FarmPlot Plant, bool Harvest) : IPlayerCommand
    {
        public bool Execute()
        {
            Plant.Harvest = Harvest;
            return true;
        }
    }

    public sealed record SetChopCommand(FarmPlot Plant, bool Chop) : IPlayerCommand
    {
        public bool Execute()
        {
            Plant.Chop = Chop;
            return true;
        }
    }
}
