namespace Technolithic
{
    public interface IInventoryCapacity
    {
        bool Accepts(Item item);

        int GetFreeSpace(Item item);
    }
}
