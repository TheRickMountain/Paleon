using Microsoft.Xna.Framework;

namespace Technolithic
{
    public sealed record HuntAnimalsCommand(Rectangle Area) : IPlayerCommand
    {
        public bool Execute()
        {
            foreach (AnimalCmp animal in TileArea.Animals(Area))
            {
                if (animal.IsDomesticated == false)
                {
                    animal.Hunt = true;
                }
            }

            return true;
        }
    }
}
