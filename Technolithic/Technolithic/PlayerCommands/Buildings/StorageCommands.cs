using System.Collections.Generic;

namespace Technolithic
{
    public sealed record SetStorageCapacityCommand(StorageBuildingCmp Storage, int Capacity) : IPlayerCommand
    {
        public bool Execute()
        {
            Storage.CurrentCapacity = Capacity;
            return true;
        }
    }

    public sealed record SetAllowanceModeCommand(StorageBuildingCmp Storage, AllowanceMode Mode) : IPlayerCommand
    {
        public bool Execute()
        {
            Storage.SetAllowanceMode(Mode);
            return true;
        }
    }

    public sealed record AllowItemCategoryCommand(StorageBuildingCmp Storage, int Category) : IPlayerCommand
    {
        public bool Execute()
        {
            Storage.AllowCategory(Category);
            return true;
        }
    }

    public sealed record ClearItemCategoryCommand(StorageBuildingCmp Storage, int Category) : IPlayerCommand
    {
        public bool Execute()
        {
            Storage.ClearCategory(Category);
            return true;
        }
    }

    // One item or a whole category ticked in the storage panel.
    public sealed record SetItemFiltersCommand(StorageBuildingCmp Storage, IReadOnlyList<Item> Items, bool Allowed) : IPlayerCommand
    {
        public bool Execute()
        {
            foreach (Item item in Items)
            {
                Storage.SetItemFilter(item, Allowed);
            }

            return true;
        }
    }
}
