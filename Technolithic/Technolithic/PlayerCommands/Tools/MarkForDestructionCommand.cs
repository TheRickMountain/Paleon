using Microsoft.Xna.Framework;
using System.Collections.Generic;

namespace Technolithic
{
    // Filters are the ones enabled when the player gave the command.
    public sealed record MarkForDestructionCommand(Rectangle Area, IReadOnlyList<DestructFilter> Filters) : IPlayerCommand
    {
        public bool Execute()
        {
            DestructFilters.MarkForDestruction(TileArea.Tiles(Area), Filters);

            return true;
        }
    }
}
