namespace Technolithic
{
    public interface ISupplyTarget : IApproachable
    {
        Inventory Inventory { get; }
    }
}
