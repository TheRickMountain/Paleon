using System;
using System.Collections.Generic;

namespace Technolithic
{
    public class StorageManager
    {

        public List<StorageBuildingCmp> Storages { get; private set; }

        private Dictionary<Item, int> itemsCount;

        public Action<Item, int> OnItemsCountChangedCallback { get; set; }

        public StorageManager()
        {
            Storages = new List<StorageBuildingCmp>();
            itemsCount = new Dictionary<Item, int>();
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

            stockpileBuilding.SetAllowanceMode(AllowanceMode.All);
        }

        private void OnStorageDeletedCallback(BuildingCmp building)
        {
            StorageBuildingCmp storageBuildingCmp = building as StorageBuildingCmp;

            Storages.Remove(storageBuildingCmp);

            storageBuildingCmp.OnBuildingDestructedCallback -= OnStorageDeletedCallback;

            storageBuildingCmp.Inventory.OnItemAddedCallback -= OnItemAddedCallback;
            storageBuildingCmp.Inventory.OnItemRemovedCallback -= OnItemRemovedCallback;
        }

        private void OnItemAddedCallback(Inventory senderInventory, Item item, int weight)
        {
            if (itemsCount.ContainsKey(item) == false)
                itemsCount.Add(item, 0);

            itemsCount[item] += weight;

            OnItemsCountChangedCallback?.Invoke(item, itemsCount[item]);
        }

        private void OnItemRemovedCallback(Inventory senderInventory, Item removedItem, int count)
        {
            if (count == 0)
                return;

            itemsCount[removedItem] -= count;

            OnItemsCountChangedCallback?.Invoke(removedItem, itemsCount[removedItem]);
        }
        
    }
}
