using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;

namespace Technolithic
{
    // The old inventory API over InventoryStore: items, reservations and expectations live in the store.
    // The owner, callbacks, the resources chart and building requirements stay here
    public class Inventory
    {
        public Dictionary<Item, int> InventoryRequired { get; private set; } = new Dictionary<Item, int>();

        public Action<Inventory, Item, int> OnRequiredItemWeightChanged { get; set; }
        public Action<Inventory, Item, int> OnItemAddedCallback { get; set; }
        public Action<Inventory, Item, int> OnItemRemovedCallback { get; set; }
        public Action<Inventory, Item, int> OnItemToAddAddedCallback { get; set; }
        public Action<Inventory, Item, int> OnReservedWeightChanged { get; set; }

        public Tile Tile { get; private set; }
        public ISupplyTarget SupplyTarget { get; private set; }
        public BuildingCmp BuildingCmp => SupplyTarget as BuildingCmp;
        public CreatureCmp CreatureCmp { get; private set; }

        public InventoryId Id { get; private set; }

        public InventoryLocator Locator { get; internal set; }

        // A released inventory belongs to a removed owner: it reads as empty and ignores changes
        public bool IsReleased => Id.IsNone;

        public int TotalItemsCount => IsReleased ? 0 : store.TotalCount(Id);
        public int TotalReservedCount => IsReleased ? 0 : store.TotalLegacyReserved(Id) + store.TotalReservedByTransfers(Id);
        public int TotalItemToAddCount => IsReleased ? 0 : store.TotalLegacyExpected(Id) + store.TotalExpectedByTransfers(Id);

        // Storages are listed in WorldManager.StoragesThatHaveItemsV2 by the items they hold
        public bool IsStorage { get; set; }
        public bool CountsInTotalResourcesChart { get; set; } = true;

        private readonly InventoryStore store;
        private readonly InventoryRole role;
        private readonly List<ItemStack> stacksBuffer = new List<ItemStack>();
        private readonly List<Item> itemsBuffer = new List<Item>();
        private readonly List<TransferId> transfersBuffer = new List<TransferId>();

        public Inventory(InventoryStore store, Tile tile) : this(store, InventoryRole.Giver)
        {
            Tile = tile;
        }

        public Inventory(InventoryStore store, ISupplyTarget supplyTarget)
            : this(store, supplyTarget is StorageBuildingCmp ? InventoryRole.Storage : InventoryRole.Building)
        {
            SupplyTarget = supplyTarget;
        }

        public Inventory(InventoryStore store, CreatureCmp creatureCmp) : this(store, InventoryRole.Hands)
        {
            CreatureCmp = creatureCmp;
        }

        private Inventory(InventoryStore store, InventoryRole role)
        {
            this.store = store;
            this.role = role;
            Id = store.Create(role, tag: this);
        }

        public static Inventory Of(InventoryStore store, InventoryId id)
        {
            return store.Exists(id) ? store.GetTag(id) as Inventory : null;
        }

        public List<ItemContainer> PopItem(Item item, int weight)
        {
            List<ItemContainer> popped = new List<ItemContainer>();

            if (IsReleased || weight <= 0)
                return popped;

            int canTake = store.CanTake(Id, item);

            if (weight > canTake)
            {
                Console.WriteLine($"Inventory: asked for {weight} {item.Name}, can take {canTake}");
                weight = canTake;

                if (weight == 0)
                    return popped;
            }

            stacksBuffer.Clear();
            store.Take(Id, item, weight, stacksBuffer);

            foreach (ItemStack stack in stacksBuffer)
                popped.Add(new ItemContainer(item, stack.Count, stack.Durability));

            RaiseRemoved(item, weight);

            return popped;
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

            if (weight < 0 || IsReleased)
            {
                Console.WriteLine($"Inventory: {weight} {item.Name} not added, released: {IsReleased}");
                return;
            }

            store.Add(Id, item, weight, newIC.Durability);

            RaiseAdded(item, weight);
        }

        // Spoiled stacks leave like popped items: the chart, callbacks and listings see them
        public void Decay(Item item, float amount, List<ItemStack> spoiled)
        {
            if (IsReleased)
                return;

            int firstSpoiled = spoiled.Count;
            store.Decay(Id, item, amount, spoiled);

            for (int i = firstSpoiled; i < spoiled.Count; i++)
                RaiseRemoved(item, spoiled[i].Count);
        }

        // The resources chart, building demand, callbacks and the storage listing see every change the same way
        private void RaiseAdded(Item item, int weight)
        {
            if (CountsInTotalResourcesChart)
                GameplayScene.Instance.TotalResourcesChart.AddItem(item, weight);

            SyncWanted(item);

            OnItemAddedCallback?.Invoke(this, item, weight);

            UpdateStorageListing(item);
        }

        private void RaiseRemoved(Item item, int weight)
        {
            if (CountsInTotalResourcesChart)
                GameplayScene.Instance.TotalResourcesChart.AddItem(item, -weight);

            SyncWanted(item);

            OnItemRemovedCallback?.Invoke(this, item, weight);

            UpdateStorageListing(item);
        }

        #region Transfers: the new labors move items with these, the old systems see the same callbacks as before

        public static TransferId ReserveTransfer(Inventory from, Inventory to, Item item, int count)
        {
            TransferId transfer = from.store.Reserve(from.Id, to.Id, item, count);

            from.OnReservedWeightChanged?.Invoke(from, item, count);
            to.OnItemToAddAddedCallback?.Invoke(to, item, count);

            return transfer;
        }

        // Returns how many were picked up: spoiled items may be missing, the target stops expecting them
        public static int PickUpTransfer(TransferId transfer, Inventory hands)
        {
            InventoryStore store = hands.store;
            TransferInfo info = store.GetTransfer(transfer);
            Inventory from = Of(store, info.From);
            Inventory to = Of(store, info.To);

            int picked = store.PickUp(transfer, hands.Id);

            if (picked > 0)
            {
                from?.RaiseRemoved(info.Item, picked);
                hands.RaiseAdded(info.Item, picked);
            }

            from?.OnReservedWeightChanged?.Invoke(from, info.Item, -info.Count);

            if (picked < info.Count)
                to?.OnItemToAddAddedCallback?.Invoke(to, info.Item, -(info.Count - picked));

            return picked;
        }

        // Returns how many were delivered: what no longer fits stays in the hands
        public static int DeliverTransfer(TransferId transfer, Inventory hands)
        {
            InventoryStore store = hands.store;
            TransferInfo info = store.GetTransfer(transfer);
            Inventory to = Of(store, info.To);

            int delivered = store.Deliver(transfer, hands.Id);

            if (delivered > 0)
            {
                hands.RaiseRemoved(info.Item, delivered);
                to?.RaiseAdded(info.Item, delivered);
            }

            to?.OnItemToAddAddedCallback?.Invoke(to, info.Item, -info.Count);

            return delivered;
        }

        // Carried items stay in the hands
        public static void CancelTransfer(InventoryStore store, TransferId transfer)
        {
            TransferInfo info = store.GetTransfer(transfer);
            Inventory from = Of(store, info.From);
            Inventory to = Of(store, info.To);

            store.Cancel(transfer);

            if (info.IsCarried == false)
                from?.OnReservedWeightChanged?.Invoke(from, info.Item, -info.Count);

            to?.OnItemToAddAddedCallback?.Invoke(to, info.Item, -info.Count);
        }

        #endregion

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

        public void ReserveItemWeight(Item item, int weight)
        {
            if (IsReleased)
                return;

            store.AdjustLegacyReserved(Id, item, weight);

            OnReservedWeightChanged?.Invoke(this, item, weight);
        }

        public int GetInventoryReservedWeight(Item item)
        {
            return IsReleased ? 0 : store.LegacyReserved(Id, item) + store.ReservedByTransfers(Id, item);
        }

        public int GetInventoryRequiredWeight(Item item)
        {
            if (!InventoryRequired.ContainsKey(item))
                return 0;
            else
                return InventoryRequired[item];
        }

        public int GetInventoryToAddWeight(Item item)
        {
            return IsReleased ? 0 : store.LegacyExpected(Id, item) + store.ExpectedByTransfers(Id, item);
        }

        public virtual int GetInventoryRequiredMinusToAddWeight(Item item)
        {
            int inventoryRequiredWeight = GetInventoryRequiredWeight(item);

            int inventoryToAddWeight = GetInventoryToAddWeight(item);

            return inventoryRequiredWeight - inventoryToAddWeight;
        }

        public int GetInventoryFactWeight(Item item)
        {
            return IsReleased ? 0 : store.Count(Id, item);
        }

        public int GetAvailableItemCount(Item item)
        {
            if (IsReleased)
                return 0;

            return store.Count(Id, item) - GetInventoryReservedWeight(item);
        }

        public void AddRequiredWeight(Item item, int weight)
        {
            if (weight == 0)
                return;

            if (!InventoryRequired.ContainsKey(item))
                InventoryRequired.Add(item, weight);
            else
                InventoryRequired[item] += weight;

            if(SupplyTarget != null)
            {
                if (GameplayScene.WorldManager.BuildingsThatRequireItemsV2.ContainsKey(item) == false)
                    GameplayScene.WorldManager.BuildingsThatRequireItemsV2.Add(item, new List<Inventory>());

                if(InventoryRequired[item] > 0)
                {
                    if (GameplayScene.WorldManager.BuildingsThatRequireItemsV2[item].Contains(this) == false)
                        GameplayScene.WorldManager.BuildingsThatRequireItemsV2[item].Add(this);
                }
                else
                {
                    if (GameplayScene.WorldManager.BuildingsThatRequireItemsV2[item].Contains(this))
                        GameplayScene.WorldManager.BuildingsThatRequireItemsV2[item].Remove(this);
                }
            }

            SyncWanted(item);

            OnRequiredItemWeightChanged?.Invoke(this, item, weight);
        }

        // Until buildings move to the new labors, demand keeps the old meaning: Required is what is still to bring,
        // so the store wants what is held plus that
        private void SyncWanted(Item item)
        {
            if (role != InventoryRole.Building || IsReleased)
                return;

            store.SetWanted(Id, item, Math.Max(0, store.Count(Id, item) + GetInventoryRequiredWeight(item)));
        }

        public void AddToAddWeight(Item item, int weight)
        {
            if (weight == 0 || IsReleased)
                return;

            store.AdjustLegacyExpected(Id, item, weight);

            OnItemToAddAddedCallback?.Invoke(this, item, weight);
        }

        public void ClearCargo()
        {
            foreach (Item item in GetItems())
                PopItem(item, GetInventoryFactWeight(item));
        }

        public void ClearRequiredWeight()
        {
            List<Item> keys = new List<Item>(InventoryRequired.Keys);

            foreach (var keyItem in keys)
            {
                int requiredWeight = InventoryRequired[keyItem];

                if (requiredWeight > 0)
                {
                    AddRequiredWeight(keyItem, -requiredWeight);
                }
            }
        }

        public List<Tuple<int, int, float>> GetItemsSaveData()
        {
            List<Tuple<int, int, float>> items = new List<Tuple<int, int, float>>();

            foreach (Item item in GetItems())
            {
                foreach (ItemStack stack in store.Stacks(Id, item))
                {
                    items.Add(Tuple.Create(item.Id, stack.Count, stack.Durability));
                }
            }

            return items.Count > 0 ? items : null;
        }

        public void ThrowCargo(Tile tile)
        {
            foreach (Item item in GetItems())
            {
                foreach (var itemContainer in PopItem(item, GetInventoryFactWeight(item)))
                {
                    tile.World.TileItems.Drop(tile, itemContainer);
                }
            }
        }

        public void ThrowCargo(Tile tile, Item item, int weight)
        {
            foreach (var itemContainer in PopItem(item, weight))
            {
                tile.World.TileItems.Drop(tile, itemContainer);
            }
        }

        // Items held now, in the order they first appeared; a new list, so the inventory may change while it's walked
        public List<Item> GetItems()
        {
            List<Item> items = new List<Item>();

            if (IsReleased == false)
                store.GetItems(Id, items);

            return items;
        }

        public Item GetFirstItem()
        {
            if (IsReleased)
                return null;

            store.GetItems(Id, itemsBuffer);

            return itemsBuffer.Count > 0 ? itemsBuffer[0] : null;
        }

        public ReadOnlySpan<ItemStack> GetStacks(Item item)
        {
            return IsReleased ? ReadOnlySpan<ItemStack>.Empty : store.Stacks(Id, item);
        }

        public void SetStorageAllowed(Item item, bool isAllowed)
        {
            if (IsReleased == false)
                store.SetAllowed(Id, item, isAllowed);
        }

        public void SetStorageCapacity(int capacity)
        {
            if (IsReleased == false)
                store.SetCapacity(Id, capacity);
        }

        public void SetLevel(int level)
        {
            if (IsReleased == false)
                store.SetLevel(Id, Math.Clamp(level, InventoryPriority.MinLevel, InventoryPriority.MaxLevel));
        }

        // Where trips to this inventory are measured to and the zones carriers reach it from
        public void GetLocation(List<int> zones, out Point position)
        {
            zones.Clear();
            position = Point.Zero;

            if (Tile != null)
            {
                position = new Point(Tile.X, Tile.Y);

                if (Tile.Room != null)
                    zones.Add(Tile.Room.Id);
            }
            else if (SupplyTarget != null)
            {
                SupplyTarget.GetLocation(zones, out position);
            }
        }

        // Called once the owner is gone; items still inside are lost, as they were with the old inventory.
        // Transfers still promising its items or space are cancelled, so the other side gets its callbacks
        public void Release()
        {
            if (IsReleased)
                return;

            store.GetTransfers(Id, transfersBuffer);

            foreach (TransferId transfer in transfersBuffer)
                CancelTransfer(store, transfer);

            foreach (Item item in GetItems())
            {
                Console.WriteLine($"Inventory: {GetInventoryFactWeight(item)} {item.Name} lost on release");

                int canTake = store.CanTake(Id, item);

                if (canTake > 0)
                {
                    stacksBuffer.Clear();
                    store.Take(Id, item, canTake, stacksBuffer);
                }
            }

            Locator?.Remove(this);

            store.Destroy(Id);
            Id = InventoryId.None;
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

                foreach (ItemStack stack in GetStacks(item))
                {
                    info += "\n" + new ItemContainer(item, stack.Count, stack.Durability).GetDurabilityInfo();
                }

                return info;
            }

            return "";
        }
    }
}
