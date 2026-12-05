using System.Collections.Generic;

namespace Technolithic
{
    // Who gives and who waits for each item inside one isolated zone. Sets, because zone ids change with walls
    // and whole zones get relisted at once
    internal class ZoneIndex
    {
        private readonly Dictionary<Item, HashSet<InventoryId>> givers = new Dictionary<Item, HashSet<InventoryId>>();
        private readonly Dictionary<Item, HashSet<InventoryId>> receivers = new Dictionary<Item, HashSet<InventoryId>>();
        private readonly HashSet<InventoryId> storages = new HashSet<InventoryId>();

        public bool IsEmpty => givers.Count == 0 && receivers.Count == 0 && storages.Count == 0;

        public void AddGiver(Item item, InventoryId id) => Add(givers, item, id);
        public void RemoveGiver(Item item, InventoryId id) => Remove(givers, item, id);
        public void CopyGivers(Item item, List<InventoryId> result) => Copy(givers, item, result);
        public void CopyGivenItems(List<Item> result) => result.AddRange(givers.Keys);

        public void AddReceiver(Item item, InventoryId id) => Add(receivers, item, id);
        public void RemoveReceiver(Item item, InventoryId id) => Remove(receivers, item, id);
        public void CopyReceivers(Item item, List<InventoryId> result) => Copy(receivers, item, result);
        public void CopyWantedItems(List<Item> result) => result.AddRange(receivers.Keys);

        public void AddStorage(InventoryId id) => storages.Add(id);
        public void RemoveStorage(InventoryId id) => storages.Remove(id);
        public void CopyStorages(List<InventoryId> result) => result.AddRange(storages);

        private static void Add(Dictionary<Item, HashSet<InventoryId>> sets, Item item, InventoryId id)
        {
            if (sets.TryGetValue(item, out HashSet<InventoryId> set) == false)
            {
                set = new HashSet<InventoryId>();
                sets.Add(item, set);
            }

            set.Add(id);
        }

        private static void Remove(Dictionary<Item, HashSet<InventoryId>> sets, Item item, InventoryId id)
        {
            HashSet<InventoryId> set = sets[item];
            set.Remove(id);

            if (set.Count == 0)
                sets.Remove(item);
        }

        private static void Copy(Dictionary<Item, HashSet<InventoryId>> sets, Item item, List<InventoryId> result)
        {
            if (sets.TryGetValue(item, out HashSet<InventoryId> set))
                result.AddRange(set);
        }
    }
}
