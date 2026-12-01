using System.Collections.Generic;

namespace Technolithic
{
    // Who gives and who waits for each item inside one isolated zone
    internal class ZoneIndex
    {
        private readonly Dictionary<Item, List<InventoryId>> givers = new Dictionary<Item, List<InventoryId>>();
        private readonly Dictionary<Item, List<InventoryId>> receivers = new Dictionary<Item, List<InventoryId>>();
        private readonly List<InventoryId> storages = new List<InventoryId>();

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

        private static void Add(Dictionary<Item, List<InventoryId>> lists, Item item, InventoryId id)
        {
            if (lists.TryGetValue(item, out List<InventoryId> list) == false)
            {
                list = new List<InventoryId>();
                lists.Add(item, list);
            }

            list.Add(id);
        }

        private static void Remove(Dictionary<Item, List<InventoryId>> lists, Item item, InventoryId id)
        {
            List<InventoryId> list = lists[item];
            list.Remove(id);

            if (list.Count == 0)
                lists.Remove(item);
        }

        private static void Copy(Dictionary<Item, List<InventoryId>> lists, Item item, List<InventoryId> result)
        {
            if (lists.TryGetValue(item, out List<InventoryId> list))
                result.AddRange(list);
        }
    }
}
