namespace Technolithic
{
    // Handles stay valid only while the record they point to is alive: a reused slot gets a new generation
    public readonly record struct InventoryId(int Index, int Generation)
    {
        public static readonly InventoryId None = default;

        public bool IsNone => Generation == 0;
    }

    public readonly record struct TransferId(int Index, int Generation)
    {
        public static readonly TransferId None = default;

        public bool IsNone => Generation == 0;
    }

    public readonly record struct TransferInfo(InventoryId From, InventoryId To, InventoryId Hands, Item Item, int Count,
        bool IsCarried);
}
