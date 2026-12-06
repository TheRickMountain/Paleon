using Microsoft.Xna.Framework;

namespace Technolithic
{
    // Buttons and toggles of the building panel and the panels opened from it.

    public sealed record SetObtainMarkCommand(int DepositId, bool Marked) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(DepositId, out DepositCmp deposit) == false)
                return false;

            deposit.IsMarkedToObtain = Marked;
            return true;
        }
    }

    public sealed record SetBeeHiveGatherCommand(int BeeHiveId, bool Gather) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(BeeHiveId, out BeeHiveBuildingCmp beeHive) == false)
                return false;

            beeHive.GatherResources = Gather;
            return true;
        }
    }

    public sealed record SetCleanManureCommand(int PenId, bool Clean) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(PenId, out AnimalPenBuildingCmp pen) == false)
                return false;

            pen.IsFlaggedToCleanManure = Clean;
            return true;
        }
    }

    public sealed record SetAnimalPenFilterCommand(int PenId, AnimalTemplate Animal, bool Allowed) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(PenId, out AnimalPenBuildingCmp pen) == false)
                return false;

            pen.SetAnimalFilter(Animal, Allowed);
            return true;
        }
    }

    public sealed record SetAutoMineCommand(int MineId, bool AutoMine) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(MineId, out MineBuildingCmp mine) == false)
                return false;

            mine.AutoMineSpawnedDeposits = AutoMine;
            return true;
        }
    }

    public sealed record ReturnHomeCommand(int TimeMachineId) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(TimeMachineId, out TimeMachine timeMachine) == false)
                return false;

            timeMachine.ReturnHome = true;
            return true;
        }
    }

    public sealed record SetDestructCommand(int BuildingId, bool Destruct) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(BuildingId, out BuildingCmp building) == false)
                return false;

            building.Destruct = Destruct;
            return true;
        }
    }

    public sealed record CancelConstructionSiteCommand(int SiteId) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(SiteId, out ConstructionSiteCmp site) == false)
                return false;

            site.Cancel();
            return true;
        }
    }

    public sealed record SetFuelFilterCommand(int BuildingId, Item Fuel, bool Allowed) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(BuildingId, out BuildingCmp building) == false)
                return false;

            building.SetFuelFilter(Fuel, Allowed);
            return true;
        }
    }

    public sealed record SetStoragePriorityCommand(int StorageId, int Priority) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(StorageId, out StorageBuildingCmp storage) == false)
                return false;

            storage.SetPriority(Priority);
            return true;
        }
    }

    public sealed record SetGateStateCommand(int GateId, GateState State) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(GateId, out GateCmp gate) == false)
                return false;

            gate.SetState(State);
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
