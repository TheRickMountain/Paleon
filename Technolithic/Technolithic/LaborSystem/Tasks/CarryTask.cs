namespace Technolithic
{
    // A creature walks to one inventory, takes items there and brings them to another inventory:
    // a pile or a storage to a storage, a construction site or any building that requires items.
    public class CarryTask : ToolRequiredTask
    {
        public ItemTransfer Transfer { get; }

        private bool isFinished;

        public CarryTask(CreatureCmp creature, Inventory from, Inventory to, Item item, int count)
            : base(creature, ToolType.Hauling)
        {
            Transfer = new ItemTransfer(from, to, item, count);
            Transfer.OnLost += OnTransferLost;
        }

        public override void Begin()
        {

        }

        public override void BeforeUpdate()
        {
            base.BeforeUpdate();

            WalkTo(Transfer.From);
        }

        public override void UpdateTask()
        {
            if (Transfer.To.GetReachableTile(Owner) == null)
            {
                Fail();
                return;
            }

            switch (Owner.Movement.MovementState)
            {
                case MovementState.Success:
                    if (Transfer.State == ItemTransferState.Reserved)
                    {
                        Transfer.PickUp(Owner.Inventory);
                        WalkTo(Transfer.To);
                    }
                    else
                    {
                        isFinished = true;
                        Transfer.Deliver(Owner.Inventory);
                        DropCargo();
                        State = TaskState.Success;
                    }
                    break;
                case MovementState.Failed:
                    WalkTo(Transfer.State == ItemTransferState.Reserved ? Transfer.From : Transfer.To);
                    break;
            }
        }

        public override void Cancel()
        {
            base.Cancel();

            Stop();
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

        private void OnTransferLost(ItemTransfer transfer)
        {
            Fail();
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

            Transfer.Cancel();
            Owner.Movement.ResetPath();
            DropCargo();
        }

        private void DropCargo()
        {
            Owner.Inventory.ThrowCargo(Owner.Movement.CurrentTile);
        }
    }
}
