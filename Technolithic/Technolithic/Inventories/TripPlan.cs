using System.Collections.Generic;

namespace Technolithic
{
    public enum TripKind
    {
        Supply,
        Haul
    }

    public readonly record struct PlannedTransfer(InventoryId From, InventoryId To, int Count);

    // One carrier trip with one item: stops in visiting order and the transfers to reserve
    public class TripPlan
    {
        public TripKind Kind { get; internal set; }
        public Item Item { get; internal set; }
        public List<InventoryId> Pickups { get; } = new List<InventoryId>();
        public List<InventoryId> Drops { get; } = new List<InventoryId>();
        public List<PlannedTransfer> Transfers { get; } = new List<PlannedTransfer>();

        public bool IsEmpty => Transfers.Count == 0;

        public int Count
        {
            get
            {
                int count = 0;

                foreach (PlannedTransfer transfer in Transfers)
                    count += transfer.Count;

                return count;
            }
        }

        internal void Clear()
        {
            Item = null;
            Pickups.Clear();
            Drops.Clear();
            Transfers.Clear();
        }
    }
}
