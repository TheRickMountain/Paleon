using System.Collections.Generic;

namespace Technolithic
{
    // One trip planned by TripPlanner: pick up at every source in order, then deliver at every target in order.
    // A stop that can't be reached is skipped and its transfers are cancelled; whatever is still in the hands
    // after the last stop is dropped, as the old labors did
    public class TripTask : ToolRequiredTask
    {
        private struct Leg
        {
            public TransferId Transfer;
            public Inventory From;
            public Inventory To;
        }

        private readonly InventoryStore store;
        private readonly Item item;
        private readonly List<Leg> legs = new List<Leg>();
        private readonly List<Inventory> stops = new List<Inventory>();
        private readonly int pickupsCount;

        private int stopIndex;
        private int carried;

        public TripTask(CreatureCmp creature, InventoryStore store, TripPlan plan) : base(creature, ToolType.Hauling)
        {
            this.store = store;
            item = plan.Item;

            foreach (PlannedTransfer planned in plan.Transfers)
            {
                Inventory from = Inventory.Of(store, planned.From);
                Inventory to = Inventory.Of(store, planned.To);

                legs.Add(new Leg
                {
                    Transfer = Inventory.ReserveTransfer(from, to, item, planned.Count),
                    From = from,
                    To = to
                });
            }

            foreach (InventoryId pickup in plan.Pickups)
                stops.Add(Inventory.Of(store, pickup));

            foreach (InventoryId drop in plan.Drops)
                stops.Add(Inventory.Of(store, drop));

            pickupsCount = plan.Pickups.Count;
        }

        public override void Begin()
        {
        }

        public override void BeforeUpdate()
        {
            base.BeforeUpdate();

            GoToStop();
        }

        public override void UpdateTask()
        {
            if (stopIndex >= stops.Count)
            {
                Finish();
                return;
            }

            switch (Owner.Movement.MovementState)
            {
                case MovementState.Success:
                    Arrive();
                    break;
                case MovementState.Failed:
                    SkipStop();
                    break;
                case MovementState.Running:
                    if (HasWorkAt(stops[stopIndex]) == false || IsStopValid(stops[stopIndex]) == false)
                        SkipStop();
                    break;
            }
        }

        public override void Cancel()
        {
            base.Cancel();

            CancelLegs(null);
            DropCarried();
        }

        private bool IsPickup => stopIndex < pickupsCount;

        private void Arrive()
        {
            Inventory stop = stops[stopIndex];

            if (IsStopValid(stop))
            {
                foreach (Leg leg in legs)
                {
                    if (store.Exists(leg.Transfer) == false)
                        continue;

                    if (IsPickup && leg.From == stop)
                        carried += Inventory.PickUpTransfer(leg.Transfer, Owner.Inventory);
                    else if (IsPickup == false && leg.To == stop)
                        carried -= Inventory.DeliverTransfer(leg.Transfer, Owner.Inventory);
                }
            }
            else
            {
                CancelLegs(stop);
            }

            NextStop();
        }

        private void SkipStop()
        {
            CancelLegs(stops[stopIndex]);
            NextStop();
        }

        private void NextStop()
        {
            stopIndex++;

            if (stopIndex >= stops.Count)
                Finish();
            else
                GoToStop();
        }

        private void GoToStop()
        {
            while (stopIndex < stops.Count)
            {
                Inventory stop = stops[stopIndex];

                if (HasWorkAt(stop) && IsStopValid(stop))
                {
                    Tile tile = GetStopTile(stop);

                    if (tile != null)
                    {
                        Owner.Movement.SetPath(tile, stop.Tile != null && stop.Tile.Room == null);
                        return;
                    }
                }

                CancelLegs(stop);
                stopIndex++;
            }

            Finish();
        }

        private void Finish()
        {
            if (State != TaskState.Running)
                return;

            DropCarried();
            State = TaskState.Success;
        }

        // A stop is worth visiting while some of its transfers are still alive
        private bool HasWorkAt(Inventory stop)
        {
            foreach (Leg leg in legs)
            {
                if (store.Exists(leg.Transfer) && (IsPickup ? leg.From == stop : leg.To == stop))
                    return true;
            }

            return false;
        }

        private bool IsStopValid(Inventory stop)
        {
            if (stop == null || stop.IsReleased)
                return false;

            if (stop.SupplyTarget != null && stop.SupplyTarget.IsDestroyed)
                return false;

            if (IsPickup == false && stop.BuildingCmp is StorageBuildingCmp storage && storage.IsItemAllowed(item) == false)
                return false;

            return true;
        }

        private Tile GetStopTile(Inventory stop)
        {
            if (stop.Tile != null)
                return stop.Tile;

            return stop.GetReachableTile(Owner);
        }

        // Cancels the transfers that still wait for this stop, or all of them when the stop is null
        private void CancelLegs(Inventory stop)
        {
            foreach (Leg leg in legs)
            {
                if (store.Exists(leg.Transfer) == false)
                    continue;

                bool waitsForStop = stop == null || (IsPickup ? leg.From == stop : leg.To == stop);

                if (waitsForStop)
                    Inventory.CancelTransfer(store, leg.Transfer);
            }
        }

        private void DropCarried()
        {
            int toDrop = System.Math.Min(carried, Owner.Inventory.GetInventoryFactWeight(item));

            if (toDrop > 0)
                Owner.Inventory.ThrowCargo(Owner.Movement.CurrentTile, item, toDrop);

            carried = 0;
        }
    }
}
