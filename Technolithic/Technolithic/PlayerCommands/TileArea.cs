using Microsoft.Xna.Framework;
using System.Collections.Generic;

namespace Technolithic
{
    // What lies in a rectangle of tiles, given in tile coordinates.
    public static class TileArea
    {
        // Column by column, the order the tools have always gone through a dragged area.
        public static IEnumerable<Tile> Tiles(Rectangle area)
        {
            World world = GameplayScene.Instance.World;

            for (int x = area.Left; x < area.Right; x++)
            {
                for (int y = area.Top; y < area.Bottom; y++)
                {
                    yield return world.GetTileAt(x, y);
                }
            }
        }

        public static IEnumerable<AnimalCmp> Animals(Rectangle area)
        {
            foreach (Entity entity in GameplayScene.Instance.CreatureLayer.Entities)
            {
                AnimalCmp animal = entity.Get<AnimalCmp>();
                Tile tile = animal?.Movement?.CurrentTile;

                if (tile != null && area.Contains(tile.X, tile.Y))
                {
                    yield return animal;
                }
            }
        }
    }
}
