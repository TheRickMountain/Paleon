using System.Collections.Generic;

namespace Technolithic
{
    public sealed record SetStorageCapacityCommand(int StorageId, int Capacity) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(StorageId, out StorageBuildingCmp storage) == false)
                return false;

            storage.CurrentCapacity = Capacity;
            return true;
        }
    }

    public sealed record SetAllowanceModeCommand(int StorageId, AllowanceMode Mode) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(StorageId, out StorageBuildingCmp storage) == false)
                return false;

            storage.SetAllowanceMode(Mode);
            return true;
        }
    }

    public sealed record AllowItemCategoryCommand(int StorageId, int Category) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(StorageId, out StorageBuildingCmp storage) == false)
                return false;

            storage.AllowCategory(Category);
            return true;
        }
    }

    public sealed record ClearItemCategoryCommand(int StorageId, int Category) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(StorageId, out StorageBuildingCmp storage) == false)
                return false;

            storage.ClearCategory(Category);
            return true;
        }
    }

    // One item or a whole category ticked in the storage panel.
    public sealed record SetItemFiltersCommand(int StorageId, IReadOnlyList<Item> Items, bool Allowed) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(StorageId, out StorageBuildingCmp storage) == false)
                return false;

            foreach (Item item in Items)
            {
                storage.SetItemFilter(item, Allowed);
            }

            return true;
        }
    }
}
