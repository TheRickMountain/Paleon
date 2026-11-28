using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Technolithic
{
    public class StorageManager
    {

        public List<StorageBuildingCmp> Storages { get; private set; }

        private Dictionary<Item, int> itemsCount;

        public Action<Item, int> OnItemsCountChangedCallback { get; set; }

        public Dictionary<int, Dictionary<Item, List<Inventory>>> StorageThatHaveEmptySpaceForItems { get; private set; } = new Dictionary<int, Dictionary<Item, List<Inventory>>>();

        public StorageManager()
        {
            Storages = new List<StorageBuildingCmp>();
            itemsCount = new Dictionary<Item, int>();
            StorageThatHaveEmptySpaceForItems.Add(0, new Dictionary<Item, List<Inventory>>());
        }

        public StorageBuildingCmp GetStorageWith(CreatureCmp creatureCmp, Item item)
        {
            if (GameplayScene.WorldManager.StoragesThatHaveItemsV2.ContainsKey(item) == false)
                return null;

            if (GameplayScene.WorldManager.StoragesThatHaveItemsV2[item].Count == 0)
                return null;

            foreach (var inventory in GameplayScene.WorldManager.StoragesThatHaveItemsV2[item])
            {
                if (inventory.GetAvailableItemCount(item) > 0 && inventory.GetReachableTile(creatureCmp) != null)
                    return inventory.BuildingCmp as StorageBuildingCmp;
            }

            return null;
        }

        public StorageBuildingCmp GetStorageWithToolItem(CreatureCmp creature, ToolType toolType)
        {
            if (ItemDatabase.Tools[creature.CreatureType].ContainsKey(toolType) == false)
                return null;

            foreach (var item in ItemDatabase.Tools[creature.CreatureType][toolType])
            {
                StorageBuildingCmp storageBuildingCmp = GetStorageWith(creature, item);
                if (storageBuildingCmp != null)
                    return storageBuildingCmp;
            }

            return null;
        }

        public void AddStorage(StorageBuildingCmp stockpileBuilding)
        {
            Storages.Add(stockpileBuilding);

            stockpileBuilding.OnBuildingDestructedCallback += OnStorageDeletedCallback;

            stockpileBuilding.Inventory.OnItemAddedCallback += OnItemAddedCallback;
            stockpileBuilding.Inventory.OnItemRemovedCallback += OnItemRemovedCallback;
            stockpileBuilding.Inventory.OnItemToAddAddedCallback += OnItemToAddAddedCallback;
            stockpileBuilding.Inventory.OnFreeSpaceChanged += UpdateFreeSpaceListing;

            stockpileBuilding.SetAllowanceMode(AllowanceMode.All);
        }

        private void OnStorageDeletedCallback(BuildingCmp building)
        {
            StorageBuildingCmp storageBuildingCmp = building as StorageBuildingCmp;

            Storages.Remove(storageBuildingCmp);
            RemoveStorageFromAllCollections(storageBuildingCmp);

            storageBuildingCmp.OnBuildingDestructedCallback -= OnStorageDeletedCallback;

            storageBuildingCmp.Inventory.OnItemAddedCallback -= OnItemAddedCallback;
            storageBuildingCmp.Inventory.OnItemToAddAddedCallback -= OnItemToAddAddedCallback;
            storageBuildingCmp.Inventory.OnItemRemovedCallback -= OnItemRemovedCallback;
            storageBuildingCmp.Inventory.OnFreeSpaceChanged -= UpdateFreeSpaceListing;
        }

        private void OnItemToAddAddedCallback(Inventory senderInventory, Item toAddItem, int toAddWeight)
        {
            UpdateFreeSpaceListing(senderInventory);
        }

        private void OnItemAddedCallback(Inventory senderInventory, Item item, int weight)
        {
            if (itemsCount.ContainsKey(item) == false)
                itemsCount.Add(item, 0);

            itemsCount[item] += weight;

            UpdateFreeSpaceListing(senderInventory);

            OnItemsCountChangedCallback?.Invoke(item, itemsCount[item]);
        }

        private void OnItemRemovedCallback(Inventory senderInventory, Item removedItem, int count)
        {
            if (count == 0)
                return;

            itemsCount[removedItem] -= count;

            UpdateFreeSpaceListing(senderInventory);

            OnItemsCountChangedCallback?.Invoke(removedItem, itemsCount[removedItem]);
        }

        // A storage is listed for an item while it has free space and allows the item
        private void UpdateFreeSpaceListing(Inventory storageInventory)
        {
            StorageBuildingCmp storage = storageInventory.BuildingCmp as StorageBuildingCmp;
            Dictionary<Item, List<Inventory>> roomListing = StorageThatHaveEmptySpaceForItems[storageInventory.GetRoom().Id];
            bool hasFreeSpace = storage.EmptySpaceCount > 0;
            bool wasListed = false;

            foreach (Item item in ItemDatabase.Items.Values)
            {
                if (hasFreeSpace && storage.IsItemAllowed(item))
                {
                    wasListed |= AddToListing(roomListing, item, storageInventory);
                }
                else if (roomListing.TryGetValue(item, out List<Inventory> storages))
                {
                    storages.Remove(storageInventory);
                }
            }

            if (wasListed)
                SortStorageThatHaveEmptySpaceForItemsByPriority();
        }

        private static bool AddToListing(Dictionary<Item, List<Inventory>> roomListing, Item item, Inventory storageInventory)
        {
            if (roomListing.TryGetValue(item, out List<Inventory> storages) == false)
            {
                storages = new List<Inventory>();
                roomListing.Add(item, storages);
            }

            if (storages.Contains(storageInventory))
                return false;

            storages.Add(storageInventory);
            return true;
        }

        private void RemoveStorageFromAllCollections(StorageBuildingCmp storageBuildingCmp)
        {
            int roomId = storageBuildingCmp.GetCenterTile().Room.Id;
            Inventory storageInventory = storageBuildingCmp.Inventory;

            foreach (var kvp in ItemDatabase.Items)
            {
                Item item = kvp.Value;
                if (StorageThatHaveEmptySpaceForItems[roomId].ContainsKey(item))
                {
                    if (StorageThatHaveEmptySpaceForItems[roomId][item].Contains(storageInventory))
                    {
                        StorageThatHaveEmptySpaceForItems[roomId][item].Remove(storageInventory);
                    }
                }
            }
        }

        public void SortStorageThatHaveEmptySpaceForItemsByPriority()
        {
            foreach (var kvp1 in StorageThatHaveEmptySpaceForItems)
            {
                foreach (var kvp2 in kvp1.Value)
                {
                    kvp2.Value.Sort(delegate (Inventory x, Inventory y)
                    {
                        int xPriority = -(x.BuildingCmp as StorageBuildingCmp).Priority;
                        int yPriority = -(y.BuildingCmp as StorageBuildingCmp).Priority;
                        return xPriority.CompareTo(yPriority);
                    });
                }
            }
        }
        
    }
}
