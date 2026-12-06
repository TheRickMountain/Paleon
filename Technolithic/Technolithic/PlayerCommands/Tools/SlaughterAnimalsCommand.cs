using Microsoft.Xna.Framework;

namespace Technolithic
{
    public sealed record SlaughterAnimalsCommand(Rectangle Area) : IPlayerCommand
    {
        public bool Execute()
        {
            foreach (AnimalCmp animal in TileArea.Animals(Area))
            {
                if (animal.IsDomesticated)
                {
                    animal.Slaughter = true;
                }
            }

            return true;
        }
    }
}
