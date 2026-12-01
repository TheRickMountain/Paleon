using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Technolithic
{
    // Items of every inventory: piles, producers, storages, buildings and creature hands.
    // Owners keep only an InventoryId. The zone index changes inside the same operations, nothing is raised outside
    public class InventoryStore
    {
        private class InventoryRecord
        {
            public int Generation;
            public bool IsAlive;
            public InventoryRole Role;
            public int Level;
            public int Capacity;
            public int TotalCount;
            public int TotalExpected;
            public int TotalLegacyExpected;
            public int TransfersCount;
            public Point Position;
            public object Tag;
            public readonly List<int> Zones = new List<int>();
            public readonly List<ItemSlot> Slots = new List<ItemSlot>();
        }

        private class ItemSlot
        {
            public Item Item;
            public readonly List<ItemStack> Stacks = new List<ItemStack>();
            public int Count;
            public int Reserved;
            public int Expected;
            public int LegacyReserved;
            public int LegacyExpected;
            public int Wanted;
            public bool IsAllowed;
            public bool IsListedAsGiver;
            public bool IsListedAsReceiver;

            // Old tasks may push their one-sided counters below zero; that never adds items or space
            public int Available => Math.Max(0, Count - Reserved - Math.Max(0, LegacyReserved));
            public int AllExpected => Expected + Math.Max(0, LegacyExpected);
        }

        private enum TransferState
        {
            Reserved,
            Carried
        }

        private class TransferRecord
        {
            public int Generation;
            public bool IsAlive;
            public InventoryId From;
            public InventoryId To;
            public InventoryId Hands;
            public Item Item;
            public int Count;
            public TransferState State;
        }

        private readonly List<InventoryRecord> inventories = new List<InventoryRecord>();
        private readonly Stack<int> freeInventories = new Stack<int>();
        private readonly List<TransferRecord> transfers = new List<TransferRecord>();
        private readonly Stack<int> freeTransfers = new Stack<int>();
        private readonly Dictionary<int, ZoneIndex> zones = new Dictionary<int, ZoneIndex>();

        #region Inventories

        // The tag lets the owner find its object by the id, the store never looks inside it
        public InventoryId Create(InventoryRole role, int level = InventoryPriority.DefaultLevel, object tag = null)
        {
            InventoryPriority.CheckLevel(level);

            int index;
            InventoryRecord record;

            if (freeInventories.Count > 0)
            {
                index = freeInventories.Pop();
                record = inventories[index];
            }
            else
            {
                index = inventories.Count;
                record = new InventoryRecord();
                inventories.Add(record);
            }

            record.Generation++;
            record.IsAlive = true;
            record.Role = role;
            record.Level = level;
            record.Capacity = 0;
            record.TotalCount = 0;
            record.TotalExpected = 0;
            record.TotalLegacyExpected = 0;
            record.TransfersCount = 0;
            record.Position = Point.Zero;
            record.Tag = tag;

            return new InventoryId(index, record.Generation);
        }

        public void Destroy(InventoryId id)
        {
            InventoryRecord record = Get(id);

            if (record.TotalCount > 0)
                throw new InvalidOperationException("Move the items out before destroying the inventory");

            if (record.TransfersCount > 0)
                throw new InvalidOperationException("Cancel the transfers before destroying the inventory");

            Unlist(id, record);

            record.IsAlive = false;
            record.Tag = null;
            record.Zones.Clear();
            record.Slots.Clear();
            freeInventories.Push(id.Index);
        }

        public bool Exists(InventoryId id)
        {
            return TryGet(id, out _);
        }

        public object GetTag(InventoryId id)
        {
            return Get(id).Tag;
        }

        public InventoryRole GetRole(InventoryId id)
        {
            return Get(id).Role;
        }

        public int GetLevel(InventoryId id)
        {
            return Get(id).Level;
        }

        public InventoryPriority GetPriority(InventoryId id)
        {
            InventoryRecord record = Get(id);

            return new InventoryPriority(record.Role, record.Level);
        }

        public void SetLevel(InventoryId id, int level)
        {
            InventoryPriority.CheckLevel(level);

            Get(id).Level = level;
        }

        // A tile position used to estimate trip lengths
        public void SetPosition(InventoryId id, Point position)
        {
            Get(id).Position = position;
        }

        public Point GetPosition(InventoryId id)
        {
            return Get(id).Position;
        }

        public void SetZones(InventoryId id, ReadOnlySpan<int> newZones)
        {
            InventoryRecord record = Get(id);

            if (HasSameZones(record, newZones))
                return;

            Unlist(id, record);

            record.Zones.Clear();

            foreach (int zone in newZones)
            {
                if (record.Zones.Contains(zone) == false)
                    record.Zones.Add(zone);
            }

            Relist(id, record);
        }

        public void SetCapacity(InventoryId id, int capacity)
        {
            if (capacity < 0)
                throw new ArgumentOutOfRangeException(nameof(capacity));

            GetWithRole(id, InventoryRole.Storage).Capacity = capacity;
        }

        public void SetAllowed(InventoryId id, Item item, bool isAllowed)
        {
            InventoryRecord record = GetWithRole(id, InventoryRole.Storage);

            GetOrCreateSlot(record, item).IsAllowed = isAllowed;
        }

        public void SetWanted(InventoryId id, Item item, int count)
        {
            if (count < 0)
                throw new ArgumentOutOfRangeException(nameof(count));

            InventoryRecord record = GetWithRole(id, InventoryRole.Building);
            ItemSlot slot = GetOrCreateSlot(record, item);

            slot.Wanted = count;

            UpdateListing(id, record, slot);
        }

        #endregion

        #region Items

        public void Add(InventoryId id, Item item, int count, float durability)
        {
            CheckCount(count);

            InventoryRecord record = Get(id);
            ItemSlot slot = GetOrCreateSlot(record, item);

            ItemStacking.Add(item, slot.Stacks, count, durability);
            slot.Count += count;
            record.TotalCount += count;

            UpdateListing(id, record, slot);
        }

        public void Consume(InventoryId id, Item item, int count)
        {
            CheckCount(count);

            InventoryRecord record = Get(id);
            ItemSlot slot = GetAvailableSlot(record, item, count);

            ItemStacking.RemoveInTakeOrder(slot.Stacks, count);
            slot.Count -= count;
            record.TotalCount -= count;

            UpdateListing(id, record, slot);
        }

        public void Move(InventoryId from, InventoryId to, Item item, int count)
        {
            CheckCount(count);
            CheckDifferent(from, to);

            InventoryRecord fromRecord = Get(from);
            InventoryRecord toRecord = Get(to);

            MoveItems(from, fromRecord, GetAvailableSlot(fromRecord, item, count), to, toRecord, count);
        }

        public int Count(InventoryId id, Item item)
        {
            return FindSlot(Get(id), item)?.Count ?? 0;
        }

        public int Available(InventoryId id, Item item)
        {
            return FindSlot(Get(id), item)?.Available ?? 0;
        }

        public int Expected(InventoryId id, Item item)
        {
            return FindSlot(Get(id), item)?.AllExpected ?? 0;
        }

        public int TotalCount(InventoryId id)
        {
            return Get(id).TotalCount;
        }

        public int FreeSpace(InventoryId id, Item item)
        {
            InventoryRecord record = Get(id);

            return FreeSpace(record, FindSlot(record, item));
        }

        public ReadOnlySpan<ItemStack> Stacks(InventoryId id, Item item)
        {
            ItemSlot slot = FindSlot(Get(id), item);

            return slot == null ? ReadOnlySpan<ItemStack>.Empty : CollectionsMarshal.AsSpan(slot.Stacks);
        }

        // Items the inventory holds now, in the order they first appeared in it
        public void GetItems(InventoryId id, List<Item> result)
        {
            result.Clear();

            foreach (ItemSlot slot in Get(id).Slots)
            {
                if (slot.Count > 0)
                    result.Add(slot.Item);
            }
        }

        // Lowers the durability of every stack; stacks that reach zero are removed and listed in spoiled
        public void Decay(InventoryId id, Item item, float amount, List<ItemStack> spoiled)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(nameof(amount));

            InventoryRecord record = Get(id);
            ItemSlot slot = FindSlot(record, item);

            if (slot == null || slot.Count == 0)
                return;

            for (int i = 0; i < slot.Stacks.Count; i++)
            {
                ItemStack stack = slot.Stacks[i];
                float durability = stack.Durability - amount;

                if (durability > 0)
                {
                    slot.Stacks[i] = stack with { Durability = durability };
                    continue;
                }

                spoiled.Add(stack with { Durability = 0 });
                slot.Stacks.RemoveAt(i);
                slot.Count -= stack.Count;
                record.TotalCount -= stack.Count;
                i--;
            }

            UpdateListing(id, record, slot);
        }

        #endregion

        #region Legacy: old tasks, removed when they move to transfers

        // Old tasks reserve and expect one side at a time and take the reserved items before releasing them.
        // The index sees these counters, so new trips don't take what an old task has promised

        public void AdjustLegacyReserved(InventoryId id, Item item, int delta)
        {
            InventoryRecord record = Get(id);
            ItemSlot slot = GetOrCreateSlot(record, item);

            slot.LegacyReserved += delta;

            UpdateListing(id, record, slot);
        }

        public void AdjustLegacyExpected(InventoryId id, Item item, int delta)
        {
            InventoryRecord record = Get(id);
            ItemSlot slot = GetOrCreateSlot(record, item);

            slot.LegacyExpected += delta;
            record.TotalLegacyExpected += delta;

            UpdateListing(id, record, slot);
        }

        public int LegacyReserved(InventoryId id, Item item)
        {
            return FindSlot(Get(id), item)?.LegacyReserved ?? 0;
        }

        public int LegacyExpected(InventoryId id, Item item)
        {
            return FindSlot(Get(id), item)?.LegacyExpected ?? 0;
        }

        public int TotalLegacyReserved(InventoryId id)
        {
            int total = 0;

            foreach (ItemSlot slot in Get(id).Slots)
                total += slot.LegacyReserved;

            return total;
        }

        public int TotalLegacyExpected(InventoryId id)
        {
            return Get(id).TotalLegacyExpected;
        }

        public int CanTake(InventoryId id, Item item)
        {
            ItemSlot slot = FindSlot(Get(id), item);

            return slot == null ? 0 : slot.Count - slot.Reserved;
        }

        // Takes in take order and lists the taken stacks. Items under the old reservation can be taken,
        // items promised to a transfer can't
        public void Take(InventoryId id, Item item, int count, List<ItemStack> taken)
        {
            CheckCount(count);

            InventoryRecord record = Get(id);
            ItemSlot slot = FindSlot(record, item);
            int canTake = slot == null ? 0 : slot.Count - slot.Reserved;

            if (canTake < count)
                throw new InvalidOperationException($"Not enough {item.Name} to take: {canTake} of {count}");

            int left = count;

            while (left > 0)
            {
                ItemStack first = slot.Stacks[0];
                int part = Math.Min(first.Count, left);

                taken.Add(first with { Count = part });
                ItemStacking.RemoveInTakeOrder(slot.Stacks, part);
                left -= part;
            }

            slot.Count -= count;
            record.TotalCount -= count;

            UpdateListing(id, record, slot);
        }

        #endregion

        #region Transfers

        public TransferId Reserve(InventoryId from, InventoryId to, Item item, int count)
        {
            CheckCount(count);
            CheckDifferent(from, to);

            InventoryRecord fromRecord = Get(from);
            InventoryRecord toRecord = Get(to);
            ItemSlot fromSlot = GetAvailableSlot(fromRecord, item, count);
            ItemSlot toSlot = GetOrCreateSlot(toRecord, item);

            if (HasLimitedSpace(toRecord.Role) && FreeSpace(toRecord, toSlot) < count)
                throw new InvalidOperationException($"Not enough space for {item.Name}");

            fromSlot.Reserved += count;
            toSlot.Expected += count;
            toRecord.TotalExpected += count;
            fromRecord.TransfersCount++;
            toRecord.TransfersCount++;

            UpdateListing(from, fromRecord, fromSlot);
            UpdateListing(to, toRecord, toSlot);

            return CreateTransfer(from, to, item, count);
        }

        // Returns how many were picked up. Promised items may have spoiled meanwhile: the carrier takes what is left,
        // the target stops expecting the rest, and a transfer with nothing left is closed
        public int PickUp(TransferId transferId, InventoryId hands)
        {
            TransferRecord transfer = Get(transferId);

            if (transfer.State != TransferState.Reserved)
                throw new InvalidOperationException("The transfer is already picked up");

            InventoryRecord fromRecord = Get(transfer.From);
            InventoryRecord handsRecord = GetWithRole(hands, InventoryRole.Hands);
            ItemSlot fromSlot = FindSlot(fromRecord, transfer.Item);

            int promisedToOthers = fromSlot.Reserved - transfer.Count;
            int picked = Math.Min(transfer.Count, Math.Max(0, fromSlot.Count - promisedToOthers));

            fromSlot.Reserved -= transfer.Count;
            fromRecord.TransfersCount--;

            if (picked < transfer.Count)
                ReleaseExpectation(transfer, transfer.Count - picked);

            if (picked == 0)
            {
                UpdateListing(transfer.From, fromRecord, fromSlot);
                Get(transfer.To).TransfersCount--;
                FreeTransfer(transferId, transfer);
                return 0;
            }

            MoveItems(transfer.From, fromRecord, fromSlot, hands, handsRecord, picked);

            handsRecord.TransfersCount++;
            transfer.Count = picked;
            transfer.Hands = hands;
            transfer.State = TransferState.Carried;

            return picked;
        }

        // Returns how many were delivered. The target may have changed on the way (a smaller storage, a forbidden item,
        // less demand): only what still fits goes in, the rest stays in the hands
        public int Deliver(TransferId transferId, InventoryId hands)
        {
            TransferRecord transfer = Get(transferId);

            if (transfer.State != TransferState.Carried || transfer.Hands != hands)
                throw new InvalidOperationException("The transfer isn't carried by these hands");

            InventoryRecord toRecord = Get(transfer.To);
            InventoryRecord handsRecord = Get(hands);
            ItemSlot toSlot = FindSlot(toRecord, transfer.Item);
            ItemSlot handsSlot = FindSlot(handsRecord, transfer.Item);

            int inHands = handsSlot == null ? 0 : handsSlot.Count - handsSlot.Reserved;
            int delivered = Math.Min(Math.Min(transfer.Count, inHands), SpaceOnDelivery(toRecord, toSlot, transfer.Count));

            toSlot.Expected -= transfer.Count;
            toRecord.TotalExpected -= transfer.Count;

            if (delivered > 0)
                MoveItems(hands, handsRecord, handsSlot, transfer.To, toRecord, delivered);
            else
                UpdateListing(transfer.To, toRecord, toSlot);

            toRecord.TransfersCount--;
            handsRecord.TransfersCount--;
            FreeTransfer(transferId, transfer);

            return delivered;
        }

        // Carried items stay in the hands: the caller drops them or takes them elsewhere
        public void Cancel(TransferId transferId)
        {
            TransferRecord transfer = Get(transferId);

            if (transfer.State == TransferState.Reserved)
            {
                InventoryRecord fromRecord = Get(transfer.From);
                ItemSlot fromSlot = FindSlot(fromRecord, transfer.Item);

                fromSlot.Reserved -= transfer.Count;
                fromRecord.TransfersCount--;

                UpdateListing(transfer.From, fromRecord, fromSlot);
            }
            else
            {
                Get(transfer.Hands).TransfersCount--;
            }

            InventoryRecord toRecord = Get(transfer.To);
            ItemSlot toSlot = FindSlot(toRecord, transfer.Item);

            toSlot.Expected -= transfer.Count;
            toRecord.TotalExpected -= transfer.Count;
            toRecord.TransfersCount--;

            UpdateListing(transfer.To, toRecord, toSlot);

            FreeTransfer(transferId, transfer);
        }

        public void CancelTransfers(InventoryId id)
        {
            Get(id);

            for (int i = 0; i < transfers.Count; i++)
            {
                if (IsInvolved(transfers[i], id))
                    Cancel(new TransferId(i, transfers[i].Generation));
            }
        }

        // Transfers that still hold a promise on this inventory: its items, its space or its hands
        public void GetTransfers(InventoryId id, List<TransferId> result)
        {
            Get(id);
            result.Clear();

            for (int i = 0; i < transfers.Count; i++)
            {
                if (IsInvolved(transfers[i], id))
                    result.Add(new TransferId(i, transfers[i].Generation));
            }
        }

        public TransferInfo GetTransfer(TransferId transferId)
        {
            TransferRecord transfer = Get(transferId);

            return new TransferInfo(transfer.From, transfer.To, transfer.Hands, transfer.Item, transfer.Count,
                transfer.State == TransferState.Carried);
        }

        public int ReservedByTransfers(InventoryId id, Item item)
        {
            return FindSlot(Get(id), item)?.Reserved ?? 0;
        }

        public int ExpectedByTransfers(InventoryId id, Item item)
        {
            return FindSlot(Get(id), item)?.Expected ?? 0;
        }

        public int TotalReservedByTransfers(InventoryId id)
        {
            int total = 0;

            foreach (ItemSlot slot in Get(id).Slots)
                total += slot.Reserved;

            return total;
        }

        public int TotalExpectedByTransfers(InventoryId id)
        {
            return Get(id).TotalExpected;
        }

        public bool Exists(TransferId transferId)
        {
            return transferId.Index >= 0 && transferId.Index < transfers.Count
                && transfers[transferId.Index].IsAlive
                && transfers[transferId.Index].Generation == transferId.Generation;
        }

        #endregion

        #region Zone index queries

        public void FindGivers(int zone, Item item, List<InventoryId> result)
        {
            result.Clear();

            if (zones.TryGetValue(zone, out ZoneIndex index))
                index.CopyGivers(item, result);
        }

        public void FindReceivers(int zone, Item item, List<InventoryId> result)
        {
            result.Clear();

            if (zones.TryGetValue(zone, out ZoneIndex index))
                index.CopyReceivers(item, result);
        }

        public void FindGivenItems(int zone, List<Item> result)
        {
            result.Clear();

            if (zones.TryGetValue(zone, out ZoneIndex index))
                index.CopyGivenItems(result);
        }

        public void FindWantedItems(int zone, List<Item> result)
        {
            result.Clear();

            if (zones.TryGetValue(zone, out ZoneIndex index))
                index.CopyWantedItems(result);
        }

        public void FindStorages(int zone, List<InventoryId> result)
        {
            result.Clear();

            if (zones.TryGetValue(zone, out ZoneIndex index))
                index.CopyStorages(result);
        }

        #endregion

        private static bool HasSameZones(InventoryRecord record, ReadOnlySpan<int> newZones)
        {
            int distinct = 0;

            for (int i = 0; i < newZones.Length; i++)
            {
                if (record.Zones.Contains(newZones[i]) == false)
                    return false;

                if (newZones.Slice(0, i).Contains(newZones[i]) == false)
                    distinct++;
            }

            return distinct == record.Zones.Count;
        }

        private void MoveItems(InventoryId from, InventoryRecord fromRecord, ItemSlot fromSlot,
            InventoryId to, InventoryRecord toRecord, int count)
        {
            ItemSlot toSlot = GetOrCreateSlot(toRecord, fromSlot.Item);

            ItemStacking.MoveInTakeOrder(fromSlot.Item, fromSlot.Stacks, toSlot.Stacks, count);

            fromSlot.Count -= count;
            fromRecord.TotalCount -= count;
            toSlot.Count += count;
            toRecord.TotalCount += count;

            UpdateListing(from, fromRecord, fromSlot);
            UpdateListing(to, toRecord, toSlot);
        }

        private static bool IsInvolved(TransferRecord transfer, InventoryId id)
        {
            if (transfer.IsAlive == false)
                return false;

            return transfer.To == id
                || (transfer.State == TransferState.Reserved && transfer.From == id)
                || (transfer.State == TransferState.Carried && transfer.Hands == id);
        }

        private void ReleaseExpectation(TransferRecord transfer, int count)
        {
            InventoryRecord toRecord = Get(transfer.To);
            ItemSlot toSlot = FindSlot(toRecord, transfer.Item);

            toSlot.Expected -= count;
            toRecord.TotalExpected -= count;

            UpdateListing(transfer.To, toRecord, toSlot);
        }

        // Free space counting this transfer's own expectation as available
        private static int SpaceOnDelivery(InventoryRecord record, ItemSlot slot, int count)
        {
            switch (record.Role)
            {
                case InventoryRole.Building:
                    return Math.Max(0, slot.Wanted - slot.Count - (slot.AllExpected - count));
                case InventoryRole.Storage:
                    if (slot.IsAllowed == false)
                        return 0;

                    int expected = record.TotalExpected - count + Math.Max(0, record.TotalLegacyExpected);
                    return Math.Max(0, record.Capacity - record.TotalCount - expected);
                default:
                    return int.MaxValue;
            }
        }

        private static int FreeSpace(InventoryRecord record, ItemSlot slot)
        {
            if (slot == null)
                return 0;

            switch (record.Role)
            {
                case InventoryRole.Building:
                    return Math.Max(0, slot.Wanted - slot.Count - slot.AllExpected);
                case InventoryRole.Storage:
                    if (slot.IsAllowed == false)
                        return 0;

                    int expected = record.TotalExpected + Math.Max(0, record.TotalLegacyExpected);
                    return Math.Max(0, record.Capacity - record.TotalCount - expected);
                default:
                    return 0;
            }
        }

        private static bool HasLimitedSpace(InventoryRole role)
        {
            return role == InventoryRole.Building || role == InventoryRole.Storage;
        }

        private static bool CanGive(InventoryRole role)
        {
            return role == InventoryRole.Giver || role == InventoryRole.Storage;
        }

        // Storages aren't listed as receivers: their space is shared by all items, the planner checks it per storage
        private void UpdateListing(InventoryId id, InventoryRecord record, ItemSlot slot)
        {
            bool shouldGive = CanGive(record.Role) && slot.Available > 0;

            if (shouldGive != slot.IsListedAsGiver)
            {
                foreach (int zone in record.Zones)
                {
                    if (shouldGive)
                        GetOrCreateZone(zone).AddGiver(slot.Item, id);
                    else
                        RemoveGiver(zone, slot.Item, id);
                }

                slot.IsListedAsGiver = shouldGive;
            }

            bool shouldReceive = record.Role == InventoryRole.Building && FreeSpace(record, slot) > 0;

            if (shouldReceive != slot.IsListedAsReceiver)
            {
                foreach (int zone in record.Zones)
                {
                    if (shouldReceive)
                        GetOrCreateZone(zone).AddReceiver(slot.Item, id);
                    else
                        RemoveReceiver(zone, slot.Item, id);
                }

                slot.IsListedAsReceiver = shouldReceive;
            }
        }

        private void Unlist(InventoryId id, InventoryRecord record)
        {
            foreach (ItemSlot slot in record.Slots)
            {
                foreach (int zone in record.Zones)
                {
                    if (slot.IsListedAsGiver)
                        RemoveGiver(zone, slot.Item, id);

                    if (slot.IsListedAsReceiver)
                        RemoveReceiver(zone, slot.Item, id);
                }

                slot.IsListedAsGiver = false;
                slot.IsListedAsReceiver = false;
            }

            if (record.Role == InventoryRole.Storage)
            {
                foreach (int zone in record.Zones)
                    RemoveStorage(zone, id);
            }
        }

        private void Relist(InventoryId id, InventoryRecord record)
        {
            if (record.Role == InventoryRole.Storage)
            {
                foreach (int zone in record.Zones)
                    GetOrCreateZone(zone).AddStorage(id);
            }

            foreach (ItemSlot slot in record.Slots)
                UpdateListing(id, record, slot);
        }

        private ZoneIndex GetOrCreateZone(int zone)
        {
            if (zones.TryGetValue(zone, out ZoneIndex index) == false)
            {
                index = new ZoneIndex();
                zones.Add(zone, index);
            }

            return index;
        }

        private void RemoveGiver(int zone, Item item, InventoryId id)
        {
            ZoneIndex index = zones[zone];
            index.RemoveGiver(item, id);
            DropIfEmpty(zone, index);
        }

        private void RemoveReceiver(int zone, Item item, InventoryId id)
        {
            ZoneIndex index = zones[zone];
            index.RemoveReceiver(item, id);
            DropIfEmpty(zone, index);
        }

        private void RemoveStorage(int zone, InventoryId id)
        {
            ZoneIndex index = zones[zone];
            index.RemoveStorage(id);
            DropIfEmpty(zone, index);
        }

        // Zone ids change with every wall, so empty zones are dropped to keep the index small
        private void DropIfEmpty(int zone, ZoneIndex index)
        {
            if (index.IsEmpty)
                zones.Remove(zone);
        }

        private static ItemSlot FindSlot(InventoryRecord record, Item item)
        {
            foreach (ItemSlot slot in record.Slots)
            {
                if (slot.Item == item)
                    return slot;
            }

            return null;
        }

        private static ItemSlot GetOrCreateSlot(InventoryRecord record, Item item)
        {
            ItemSlot slot = FindSlot(record, item);

            if (slot == null)
            {
                slot = new ItemSlot { Item = item };
                record.Slots.Add(slot);
            }

            return slot;
        }

        private static ItemSlot GetAvailableSlot(InventoryRecord record, Item item, int count)
        {
            ItemSlot slot = FindSlot(record, item);

            if (slot == null || slot.Available < count)
                throw new InvalidOperationException($"Not enough {item.Name} available: {slot?.Available ?? 0} of {count}");

            return slot;
        }

        private TransferId CreateTransfer(InventoryId from, InventoryId to, Item item, int count)
        {
            int index;
            TransferRecord transfer;

            if (freeTransfers.Count > 0)
            {
                index = freeTransfers.Pop();
                transfer = transfers[index];
            }
            else
            {
                index = transfers.Count;
                transfer = new TransferRecord();
                transfers.Add(transfer);
            }

            transfer.Generation++;
            transfer.IsAlive = true;
            transfer.From = from;
            transfer.To = to;
            transfer.Hands = InventoryId.None;
            transfer.Item = item;
            transfer.Count = count;
            transfer.State = TransferState.Reserved;

            return new TransferId(index, transfer.Generation);
        }

        private void FreeTransfer(TransferId transferId, TransferRecord transfer)
        {
            transfer.IsAlive = false;
            transfer.Item = null;
            freeTransfers.Push(transferId.Index);
        }

        private bool TryGet(InventoryId id, out InventoryRecord record)
        {
            record = null;

            if (id.Index < 0 || id.Index >= inventories.Count)
                return false;

            InventoryRecord candidate = inventories[id.Index];

            if (candidate.IsAlive == false || candidate.Generation != id.Generation)
                return false;

            record = candidate;
            return true;
        }

        private InventoryRecord Get(InventoryId id)
        {
            if (TryGet(id, out InventoryRecord record) == false)
                throw new InvalidOperationException($"Inventory {id} doesn't exist");

            return record;
        }

        private InventoryRecord GetWithRole(InventoryId id, InventoryRole role)
        {
            InventoryRecord record = Get(id);

            if (record.Role != role)
                throw new InvalidOperationException($"Inventory {id} is {record.Role}, expected {role}");

            return record;
        }

        private TransferRecord Get(TransferId transferId)
        {
            if (Exists(transferId) == false)
                throw new InvalidOperationException($"Transfer {transferId} doesn't exist");

            return transfers[transferId.Index];
        }

        private static void CheckCount(int count)
        {
            if (count <= 0)
                throw new ArgumentOutOfRangeException(nameof(count), count, "Count must be positive");
        }

        private static void CheckDifferent(InventoryId from, InventoryId to)
        {
            if (from == to)
                throw new ArgumentException("Source and target must be different inventories");
        }
    }
}
