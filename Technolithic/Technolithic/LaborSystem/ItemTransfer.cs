using System;

namespace Technolithic
{
    public enum ItemTransferState
    {
        Reserved,
        Carried,
        Delivered,
        Canceled
    }

    // Items of one kind on their way from one inventory to another.
    // Until delivery they are reserved at the source and counted as incoming at the target,
    // so nobody else takes them or brings the same items.
    public sealed class ItemTransfer
    {
        public Inventory From { get; }
        public Inventory To { get; }
        public Item Item { get; }
        public int Count { get; private set; }
        public ItemTransferState State { get; private set; } = ItemTransferState.Reserved;

        public bool IsActive => State == ItemTransferState.Reserved || State == ItemTransferState.Carried;

        // The target no longer needs the items, or the source or the target is gone. The transfer is already canceled.
        public Action<ItemTransfer> OnLost { get; set; }

        public ItemTransfer(Inventory from, Inventory to, Item item, int count)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count, nameof(count));

            From = from;
            To = to;
            Item = item;
            Count = count;

            From.ReserveItemWeight(Item, Count);
            To.AddToAddWeight(Item, Count);

            From.OnItemRemovedCallback += OnSourceItemRemoved;
            From.OnRemoved += OnInventoryRemoved;
            To.OnFreeSpaceChanged += OnTargetFreeSpaceChanged;
            To.OnRemoved += OnInventoryRemoved;
        }

        public void PickUp(Inventory carrier)
        {
            if (State != ItemTransferState.Reserved)
                throw new InvalidOperationException($"Can't pick up a {State} transfer");

            StopWatchingSource();

            // Unreserve first: otherwise other transfers from this source would see a shortage while the items are popped
            From.ReserveItemWeight(Item, -Count);
            MoveItems(From, carrier);

            State = ItemTransferState.Carried;
        }

        // If the target needed fewer items on the way, the rest stays with the carrier
        public void Deliver(Inventory carrier)
        {
            if (State != ItemTransferState.Carried)
                throw new InvalidOperationException($"Can't deliver a {State} transfer");

            StopWatchingTarget();

            To.AddToAddWeight(Item, -Count);
            MoveItems(carrier, To);

            State = ItemTransferState.Delivered;
        }

        // Carried items stay with the carrier
        public void Cancel()
        {
            if (IsActive == false)
                return;

            if (State == ItemTransferState.Reserved)
            {
                StopWatchingSource();
                From.ReserveItemWeight(Item, -Count);
            }

            StopWatchingTarget();
            To.AddToAddWeight(Item, -Count);

            State = ItemTransferState.Canceled;
        }

        private void OnSourceItemRemoved(Inventory source, Item removedItem, int removedCount)
        {
            if (removedItem != Item)
                return;

            int shortage = -source.GetAvailableItemCount(Item);
            if (shortage > 0)
                Reduce(shortage);
        }

        private void OnTargetFreeSpaceChanged(Inventory target)
        {
            if (target.Accepts(Item) == false)
            {
                Lose();
                return;
            }

            int excess = -target.GetFreeSpace(Item);
            if (excess > 0)
                Reduce(excess);
        }

        private void OnInventoryRemoved(Inventory inventory)
        {
            Lose();
        }

        private void Reduce(int count)
        {
            if (count >= Count)
            {
                Lose();
                return;
            }

            Count -= count;

            if (State == ItemTransferState.Reserved)
                From.ReserveItemWeight(Item, -count);

            To.AddToAddWeight(Item, -count);
        }

        private void Lose()
        {
            if (IsActive == false)
                return;

            Cancel();

            OnLost?.Invoke(this);
        }

        private void MoveItems(Inventory source, Inventory target)
        {
            foreach (ItemContainer itemContainer in source.PopItem(Item, Count))
            {
                target.AddCargo(itemContainer);
            }
        }

        private void StopWatchingSource()
        {
            From.OnItemRemovedCallback -= OnSourceItemRemoved;
            From.OnRemoved -= OnInventoryRemoved;
        }

        private void StopWatchingTarget()
        {
            To.OnFreeSpaceChanged -= OnTargetFreeSpaceChanged;
            To.OnRemoved -= OnInventoryRemoved;
        }
    }
}
