using System;
using System.Collections.Generic;
using System.Linq;

namespace Technolithic
{
    public class Inventory
    {
        private const float ALLOWED_DURABILITY_DIFFERENCE = 0.2f;

        public Dictionary<Item, List<ItemContainer>> ItemItemContainerPair = new Dictionary<Item, List<ItemContainer>>();
        public Dictionary<Item, int> InventoryToAdd { get; private set; }
        private Dictionary<Item, int> inventoryRequired;
        private Dictionary<Item, int> inventoryReserved;
        private Dictionary<Item, int> inventoryFactWeight;

        public int TotalItemToAddCount { get; set; }

        public Action<Inventory> OnFreeSpaceChanged { get; set; }
        public Action<Inventory> OnRemoved { get; set; }
        public Action<Inventory, Item, int> OnItemAddedCallback { get; set; }
        public Action<Inventory, Item, int> OnItemRemovedCallback { get; set; }
        public Action<Inventory, Item, int> OnItemToAddAddedCallback { get; set; }
        public Action<Inventory, Item, int> OnReservedWeightChanged { get; set; }

        public Tile Tile { get; private set; }
        public ISupplyTarget SupplyTarget { get; private set; }
        public BuildingCmp BuildingCmp => SupplyTarget as BuildingCmp;
        public CreatureCmp CreatureCmp { get; private set; }

        public int TotalItemsCount { get; private set; }
        public int TotalReservedCount { get; private set; }

        // Storages are listed in WorldManager.StoragesThatHaveItemsV2 by the items they hold
        public bool IsStorage { get; set; }
        public bool CountsInTotalResourcesChart { get; set; } = true;

        public IInventoryCapacity Capacity { get; set; }

        public Inventory(Tile tile)
        {
            Tile = tile;
            Initialize();
        }

        public Inventory(ISupplyTarget supplyTarget)
        {
            SupplyTarget = supplyTarget;
            Initialize();
        }

        public Inventory(CreatureCmp creatureCmp)
        {
            CreatureCmp = creatureCmp;
            Initialize();
        }

        private void Initialize()
        {
            InventoryToAdd = new Dictionary<Item, int>();
            inventoryRequired = new Dictionary<Item, int>();
            inventoryReserved = new Dictionary<Item, int>();
            inventoryFactWeight = new Dictionary<Item, int>();
        }

        public void PopItemContainer(ItemContainer itemContainer)
        {
            Item item = itemContainer.Item;
            int weight = itemContainer.FactWeight;
            List<ItemContainer> inventoryItemContainers = ItemItemContainerPair[item];

            inventoryFactWeight[item] -= itemContainer.FactWeight;

            if (CountsInTotalResourcesChart)
                GameplayScene.Instance.TotalResourcesChart.AddItem(item, -weight);

            inventoryItemContainers.Remove(itemContainer);

            TotalItemsCount -= weight;

            OnItemRemovedCallback?.Invoke(this, item, weight);

            UpdateStorageListing(item);
        }

        public List<ItemContainer> PopItem(Item item, int weight)
        {
            int lastWeight = weight;
            List<ItemContainer> toPopItemContainers = new List<ItemContainer>();

            List<ItemContainer> inventoryItemContainers = ItemItemContainerPair[item];

            inventoryFactWeight[item] -= weight;

            if (CountsInTotalResourcesChart)
                GameplayScene.Instance.TotalResourcesChart.AddItem(item, -weight);

            foreach (var itemContainer in inventoryItemContainers)
            {
                if(itemContainer.FactWeight > weight)
                {
                    itemContainer.FactWeight -= weight;
                    toPopItemContainers.Add(new ItemContainer(item, weight, itemContainer.Durability));
                    break;
                }
                else
                {
                    weight -= itemContainer.FactWeight;
                    toPopItemContainers.Add(new ItemContainer(item, itemContainer.FactWeight, itemContainer.Durability));
                    itemContainer.FactWeight = 0;
                }
            }

            // Удаление всех пустых itemContainer
            for (int i = inventoryItemContainers.Count - 1; i >= 0; i--)
            {
                if (inventoryItemContainers[i].FactWeight == 0)
                {
                    inventoryItemContainers.RemoveAt(i);
                }
            }

            TotalItemsCount -= lastWeight;

            OnItemRemovedCallback?.Invoke(this, item, lastWeight);

            UpdateStorageListing(item);

            return toPopItemContainers;
        }

        public void AddCargo(Item item, int weight)
        {
            AddCargo(new ItemContainer(item, weight, item.Durability));
        }

        public void AddCargo(Item item, int weight, float durability)
        {
            AddCargo(new ItemContainer(item, weight, durability));
        }

        public void AddCargo(ItemContainer newIC)
        {
            if (newIC == null)
                throw new ArgumentNullException();

            if (newIC.FactWeight == 0)
                return;

            Item item = newIC.Item;
            int weight = newIC.FactWeight;

            if (CountsInTotalResourcesChart)
                GameplayScene.Instance.TotalResourcesChart.AddItem(item, weight);

            if (inventoryFactWeight.ContainsKey(item) == false)
            {
                inventoryFactWeight.Add(item, weight);
            }
            else
            {
                inventoryFactWeight[item] += weight;
            }

            // Если инвентарь уже имеет предмет, то удаляем добавляемый itemContainer и прибавляем его общий вес к старому itemContainer
            if (ItemItemContainerPair.ContainsKey(item))
            {
                if (item.IsStackable)
                {
                    List<ItemContainer> itemContainers = ItemItemContainerPair[item];
                    ItemContainer oldIC = FindItemContainerToStackWith(newIC, itemContainers);

                    if (oldIC != null)
                    {
                        oldIC.Durability = CalculateAverageDurability(oldIC.FactWeight, oldIC.Durability,
                                newIC.FactWeight, newIC.Durability);

                        oldIC.FactWeight = oldIC.FactWeight + newIC.FactWeight;
                    }
                    else
                    {
                        itemContainers.Add(newIC);
                    }

                    // INFO: Sorting the array of products from stale to the freshest, so
                    // that when creatures choose products, they choose the stale ones
                    itemContainers.Sort((x, y) => x.Durability.CompareTo(y.Durability));
                }
                else
                {
                    bool success = false;
                    foreach (var itemContainer in ItemItemContainerPair[item])
                    {
                        if (itemContainer.Durability == newIC.Durability)
                        {
                            itemContainer.FactWeight += newIC.FactWeight;
                            newIC.FactWeight = 0;
                            success = true;
                            break;
                        }
                    }

                    if (success == false)
                    {
                        ItemItemContainerPair[item].Add(newIC);
                    }
                }
            }
            else
            {
                ItemItemContainerPair.Add(item, new List<ItemContainer>() { newIC });
            }

            TotalItemsCount += weight;

            OnItemAddedCallback?.Invoke(this, item, weight);

            UpdateStorageListing(item);
        }

        private void UpdateStorageListing(Item item)
        {
            if (IsStorage == false)
                return;

            Dictionary<Item, List<Inventory>> storagesThatHaveItems = GameplayScene.WorldManager.StoragesThatHaveItemsV2;
            bool hasItem = GetInventoryFactWeight(item) > 0;

            if (storagesThatHaveItems.TryGetValue(item, out List<Inventory> storages) == false)
            {
                if (hasItem == false)
                    return;

                storages = new List<Inventory>();
                storagesThatHaveItems.Add(item, storages);
            }

            bool isListed = storages.Contains(this);

            if (hasItem && isListed == false)
            {
                storages.Add(this);
            }
            else if (hasItem == false && isListed)
            {
                storages.Remove(this);
            }
        }

        private ItemContainer FindItemContainerToStackWith(ItemContainer ic, List<ItemContainer> icList)
        {
            for (int i = 0; i < icList.Count; i++)
            {
                ItemContainer oldIc = icList[i];

                if (CanStack(ic, oldIc, ALLOWED_DURABILITY_DIFFERENCE)) return oldIc;
            }

            return null;
        }

        private float CalculateAverageDurability(int amount1, float durability1, int amount2, float durability2)
        {
            int totalAmount = amount1 + amount2;

            return (amount1 * durability1 + amount2 * durability2) / totalAmount;
        }

        private bool CanStack(ItemContainer ic1, ItemContainer ic2, float allowedDurabilityDifference)
        {
            if (ic1.Item != ic2.Item) return false;

            if (ic1.Item.IsStackable == false || ic2.Item.IsStackable == false) return false;

            if (ic1.Item.Durability <= 0) return true;

            float durabilityPercent1 = ic1.Durability / ic1.Item.Durability;

            float durabilityPercent2 = ic2.Durability / ic2.Item.Durability;

            float durabilityDiff = Math.Abs(durabilityPercent1 - durabilityPercent2);

            return durabilityDiff <= allowedDurabilityDifference;
        }

        public void ReserveItemWeight(Item item, int weight)
        {
            TotalReservedCount += weight;

            if (inventoryReserved.ContainsKey(item) == false)
                inventoryReserved.Add(item, weight);
            else
                inventoryReserved[item] += weight;

            OnReservedWeightChanged?.Invoke(this, item, weight);
        }

        public int GetInventoryReservedWeight(Item item)
        {
            if (!inventoryReserved.ContainsKey(item))
                return 0;
            else
                return inventoryReserved[item];
        }

        public int GetInventoryRequiredWeight(Item item)
        {
            if (!inventoryRequired.ContainsKey(item))
                return 0;
            else
                return inventoryRequired[item];
        }

        public int GetInventoryToAddWeight(Item item)
        {
            if (!InventoryToAdd.ContainsKey(item))
                return 0;
            else
                return InventoryToAdd[item];
        }

        public virtual int GetInventoryRequiredMinusToAddWeight(Item item)
        {
            int inventoryRequiredWeight = GetInventoryRequiredWeight(item);

            int inventoryToAddWeight = GetInventoryToAddWeight(item);

            return inventoryRequiredWeight - inventoryToAddWeight;
        }

        public int GetInventoryFactWeight(Item item)
        {
            if (!inventoryFactWeight.ContainsKey(item))
                return 0;

            return inventoryFactWeight[item];
        }

        public int GetAvailableItemCount(Item item)
        {
            int factWeight = GetInventoryFactWeight(item);
            int reservedWeight = GetInventoryReservedWeight(item);

            return factWeight - reservedWeight;
        }

        public void AddRequiredWeight(Item item, int weight)
        {
#if DEBUG
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(weight, nameof(weight));
#endif

            if (!inventoryRequired.ContainsKey(item))
                inventoryRequired.Add(item, weight);
            else
                inventoryRequired[item] += weight;

            if(SupplyTarget != null)
            {
                if (GameplayScene.WorldManager.BuildingsThatRequireItemsV2.ContainsKey(item) == false)
                    GameplayScene.WorldManager.BuildingsThatRequireItemsV2.Add(item, new List<Inventory>());

                if (GameplayScene.WorldManager.BuildingsThatRequireItemsV2[item].Contains(this) == false)
                    GameplayScene.WorldManager.BuildingsThatRequireItemsV2[item].Add(this);
            }

            NotifyFreeSpaceChanged();
        }

        // Arriving items cover what was required
        public void CoverRequiredWeight(Item item, int count)
        {
            int covered = Math.Min(count, GetInventoryRequiredWeight(item));
            if (covered > 0)
            {
                ReduceRequiredWeight(item, covered);
            }
        }

        public void ReduceRequiredWeight(Item item, int weight)
        {
#if DEBUG
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(weight, nameof(weight));
#endif

            inventoryRequired[item] -= weight;

#if DEBUG
            ArgumentOutOfRangeException.ThrowIfNegative(inventoryRequired[item]);
#endif

            if (SupplyTarget != null && 
                inventoryRequired[item] == 0 &&
                GameplayScene.WorldManager.BuildingsThatRequireItemsV2.ContainsKey(item))
            {
                GameplayScene.WorldManager.BuildingsThatRequireItemsV2[item].Remove(this);
            }

            NotifyFreeSpaceChanged();
        }

        public bool Accepts(Item item)
        {
            return Capacity == null || Capacity.Accepts(item);
        }

        // Counts the items on the way too, so it is negative when more is on the way than fits, e.g. after a storage got smaller
        public int GetFreeSpace(Item item)
        {
            if (Accepts(item) == false)
                return 0;

            if (Capacity != null)
                return Capacity.GetFreeSpace(item);

            return GetInventoryRequiredMinusToAddWeight(item);
        }

        public void NotifyFreeSpaceChanged()
        {
            OnFreeSpaceChanged?.Invoke(this);
        }

        public void NotifyRemoved()
        {
            OnRemoved?.Invoke(this);
        }

        public void AddToAddWeight(Item item, int weight)
        {
            if (weight == 0)
                return;

            if (!InventoryToAdd.ContainsKey(item))
                InventoryToAdd.Add(item, weight);
            else
                InventoryToAdd[item] += weight;

            TotalItemToAddCount += weight;

            OnItemToAddAddedCallback?.Invoke(this, item, weight);
        }

        public void ClearCargo()
        {
            foreach (var kvp in ItemItemContainerPair)
            {
                Item item = kvp.Key;
                int factWeight = GetInventoryFactWeight(item);
                if (factWeight == 0)
                    continue;

                foreach (var itemContainer in PopItem(item, factWeight))
                {
                   
                }
            }

            ItemItemContainerPair.Clear();
        }

        public void ClearRequiredWeight()
        {
            List<Item> keys = [.. inventoryRequired.Keys];

            foreach (var keyItem in keys)
            {
                int requiredWeight = inventoryRequired[keyItem];

                if (requiredWeight > 0)
                {
                    ReduceRequiredWeight(keyItem, requiredWeight);
                }
            }
        }

        public List<Tuple<int, int, float>> GetItemsSaveData()
        {
            List<Tuple<int, int, float>> items = new List<Tuple<int, int, float>>();

            foreach (var kvp in ItemItemContainerPair)
            {
                foreach (var itemContainer in kvp.Value)
                {
                    items.Add(Tuple.Create(itemContainer.Item.Id, itemContainer.FactWeight, itemContainer.Durability));
                }
            }

            return items.Count > 0 ? items : null;
        }

        public void ThrowCargo(Tile tile)
        {
            foreach(var kvp in ItemItemContainerPair)
            {
                Item item = kvp.Key;
                int factWeight = GetInventoryFactWeight(item);
                if (factWeight == 0)
                    continue;
                    
                foreach (var itemContainer in PopItem(item, factWeight))
                {
                    tile.World.TileItems.Drop(tile, itemContainer);
                }
            }

            ItemItemContainerPair.Clear();
        }

        public void ThrowCargo(Tile tile, Item item, int weight)
        {
            foreach (var itemContainer in PopItem(item, weight))
            {
                tile.World.TileItems.Drop(tile, itemContainer);
            }
        }

        public IEnumerable<KeyValuePair<Item, List<ItemContainer>>> GetCargoEnumerable()
        {
            return ItemItemContainerPair.AsEnumerable();
        }

        public Tile GetReachableTile(CreatureCmp creatureCmp)
        {
            if(Tile != null && Tile.Room != null && Tile.Room.Id == creatureCmp.Movement.CurrentTile.Room.Id)
            {
                return Tile;
            }

            if(SupplyTarget != null)
            {
                return SupplyTarget.GetApproachableTile(creatureCmp);
            }

            return null;
        }

        // The pile's tile or the center of the building, for choosing the nearest inventory
        public Tile GetLocation()
        {
            return Tile ?? SupplyTarget?.GetCenterTile();
        }

        public Room GetRoom()
        {
            if (Tile != null)
            {
                return Tile.Room;
            }

            if (SupplyTarget != null)
            {
                return SupplyTarget.GetRoom();
            }

            return null;
        }

        public string GetInformation(Item item)
        {
            return CreateInformation(item);
        }

        private string CreateInformation(Item item)
        {
            if (item.Durability > 0)
            {
                string info;

                info = $"\n{Localization.GetLocalizedText("durability")}:";

                List<ItemContainer> itemContainers = ItemItemContainerPair[item];

                foreach(var itemContainer in itemContainers)
                {
                    info += "\n" + itemContainer.GetDurabilityInfo();
                }

                return info;
            }

            return "";
        }
    }
}
