using Microsoft.Xna.Framework;

namespace Technolithic
{
    // Buttons and toggles of the building panel and the panels opened from it.

    public sealed record SetObtainMarkCommand(DepositCmp Deposit, bool Marked) : IPlayerCommand
    {
        public bool Execute()
        {
            Deposit.IsMarkedToObtain = Marked;
            return true;
        }
    }

    public sealed record SetBeeHiveGatherCommand(BeeHiveBuildingCmp BeeHive, bool Gather) : IPlayerCommand
    {
        public bool Execute()
        {
            BeeHive.GatherResources = Gather;
            return true;
        }
    }

    public sealed record SetCleanManureCommand(AnimalPenBuildingCmp Pen, bool Clean) : IPlayerCommand
    {
        public bool Execute()
        {
            Pen.IsFlaggedToCleanManure = Clean;
            return true;
        }
    }

    public sealed record SetAnimalPenFilterCommand(AnimalPenBuildingCmp Pen, AnimalTemplate Animal, bool Allowed) : IPlayerCommand
    {
        public bool Execute()
        {
            Pen.SetAnimalFilter(Animal, Allowed);
            return true;
        }
    }

    public sealed record SetAutoMineCommand(MineBuildingCmp Mine, bool AutoMine) : IPlayerCommand
    {
        public bool Execute()
        {
            Mine.AutoMineSpawnedDeposits = AutoMine;
            return true;
        }
    }

    public sealed record ReturnHomeCommand(TimeMachine TimeMachine) : IPlayerCommand
    {
        public bool Execute()
        {
            TimeMachine.ReturnHome = true;
            return true;
        }
    }

    public sealed record SetDestructCommand(BuildingCmp Building, bool Destruct) : IPlayerCommand
    {
        public bool Execute()
        {
            Building.Destruct = Destruct;
            return true;
        }
    }

    public sealed record CancelConstructionSiteCommand(ConstructionSiteCmp Site) : IPlayerCommand
    {
        public bool Execute()
        {
            Site.Cancel();
            return true;
        }
    }

    public sealed record SetFuelFilterCommand(BuildingCmp Building, Item Fuel, bool Allowed) : IPlayerCommand
    {
        public bool Execute()
        {
            Building.SetFuelFilter(Fuel, Allowed);
            return true;
        }
    }

    public sealed record SetStoragePriorityCommand(StorageBuildingCmp Storage, int Priority) : IPlayerCommand
    {
        public bool Execute()
        {
            Storage.SetPriority(Priority);
            return true;
        }
    }

    public sealed record SetGateStateCommand(GateCmp Gate, GateState State) : IPlayerCommand
    {
        public bool Execute()
        {
            Gate.SetState(State);
            return true;
        }
    }

    // Marks a wall, floor, canal or farmland on one tile for removal, or cancels the mark.
    public sealed record SetLayerDestructionCommand(Point Tile, ITileLayer Layer, bool Marked) : IPlayerCommand
    {
        public bool Execute()
        {
            Tile tile = GameplayScene.Instance.World.GetTileAt(Tile.X, Tile.Y);

            if (TileLayerDestruction.IsMarked(tile, Layer) != Marked)
            {
                TileLayerDestruction.Toggle(tile, Layer);
            }

            return true;
        }
    }
}
