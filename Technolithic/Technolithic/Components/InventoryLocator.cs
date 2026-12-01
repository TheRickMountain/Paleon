using Microsoft.Xna.Framework;
using System.Collections.Generic;

namespace Technolithic
{
    // Keeps the position and zones of placed inventories in the store in step with the map.
    // Zone ids change whenever walkability changes, so every placed inventory is relocated then
    public class InventoryLocator
    {
        private readonly InventoryStore store;
        private readonly HashSet<Inventory> placed = new HashSet<Inventory>();
        private readonly List<int> zones = new List<int>();

        public IReadOnlyCollection<Inventory> Placed => placed;

        public InventoryLocator(InventoryStore store)
        {
            this.store = store;
        }

        public void Place(Inventory inventory)
        {
            if (inventory.IsReleased)
                return;

            placed.Add(inventory);
            inventory.Locator = this;

            Locate(inventory);
        }

        public void Remove(Inventory inventory)
        {
            placed.Remove(inventory);
        }

        public void LocateAll()
        {
            foreach (Inventory inventory in placed)
                Locate(inventory);
        }

        private void Locate(Inventory inventory)
        {
            inventory.GetLocation(zones, out Point position);

            store.SetPosition(inventory.Id, position);
            store.SetZones(inventory.Id, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(zones));
        }
    }
}
