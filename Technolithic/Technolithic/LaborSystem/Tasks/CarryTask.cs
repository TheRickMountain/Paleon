using System;
using System.Collections.Generic;
using System.Linq;

namespace Technolithic
{
    // A creature takes items of one kind from one inventory and brings them to one or several others, in the given order.
    // Every update it looks again for the next transfer to deliver, so a transfer canceled on the way is simply skipped.
    public class CarryTask : ToolRequiredTask
    {
        public IReadOnlyList<ItemTransfer> Transfers => transfers;

        private readonly List<ItemTransfer> transfers;
        private readonly Inventory from;
        private ItemTransfer deliveringNow;
        private bool itemsWereTaken;
        private bool anythingWasDelivered;
        private bool isFinished;

        public CarryTask(CreatureCmp creature, params ItemTransfer[] transfers)
            : base(creature, ToolType.Hauling)
        {
            if (transfers.Length == 0)
                throw new ArgumentException("A carry task needs at least one transfer", nameof(transfers));

            from = transfers[0].From;
            Item item = transfers[0].Item;

            if (transfers.Any(transfer => transfer.From != from || transfer.Item != item))
                throw new ArgumentException("All transfers of a carry task take the same item from the same inventory", nameof(transfers));

            this.transfers = transfers.ToList();
        }

        public override void Begin()
        {

        }

        public override void BeforeUpdate()
        {
            base.BeforeUpdate();

            WalkTo(from);
        }

        public override void UpdateTask()
        {
            if (itemsWereTaken)
                UpdateDelivering();
            else
                UpdatePickingUp();
        }

        public override void Cancel()
        {
            base.Cancel();

            Stop();
        }

        private void UpdatePickingUp()
        {
            // Items for a target the creature can't reach aren't worth taking
            foreach (ItemTransfer transfer in transfers.Where(transfer => transfer.IsActive))
            {
                if (transfer.To.GetReachableTile(Owner) == null)
                    transfer.Cancel();
            }

            if (transfers.Any(transfer => transfer.IsActive) == false)
            {
                Fail();
                return;
            }

            switch (Owner.Movement.MovementState)
            {
                case MovementState.Success:
                    foreach (ItemTransfer transfer in transfers.Where(transfer => transfer.IsActive))
                    {
                        transfer.PickUp(Owner.Inventory);
                    }

                    itemsWereTaken = true;
                    break;
                case MovementState.Failed:
                    WalkTo(from);
                    break;
            }
        }

        private void UpdateDelivering()
        {
            ItemTransfer next = transfers.FirstOrDefault(transfer => transfer.State == ItemTransferState.Carried);

            if (next == null)
            {
                Finish();
                return;
            }

            if (next.To.GetReachableTile(Owner) == null)
            {
                next.Cancel();
                return;
            }

            if (next != deliveringNow)
            {
                deliveringNow = next;
                WalkTo(next.To);
                return;
            }

            switch (Owner.Movement.MovementState)
            {
                case MovementState.Success:
                    next.Deliver(Owner.Inventory);
                    anythingWasDelivered = true;
                    break;
                case MovementState.Failed:
                    WalkTo(next.To);
                    break;
            }
        }

        private void WalkTo(Inventory inventory)
        {
            Tile tile = inventory.GetReachableTile(Owner);

            if (tile == null)
            {
                Fail();
                return;
            }

            Owner.Movement.SetPath(tile, false);
        }

        // Whatever is still carried was no longer needed on the way
        private void Finish()
        {
            isFinished = true;

            DropCargo();

            State = anythingWasDelivered ? TaskState.Success : TaskState.Failed;
        }

        private void Fail()
        {
            if (isFinished)
                return;

            State = TaskState.Failed;

            Stop();
        }

        private void Stop()
        {
            if (isFinished)
                return;

            isFinished = true;

            foreach (ItemTransfer transfer in transfers)
            {
                transfer.Cancel();
            }

            Owner.Movement.ResetPath();
            DropCargo();
        }

        private void DropCargo()
        {
            Owner.Inventory.ThrowCargo(Owner.Movement.CurrentTile);
        }
    }
}
