using Microsoft.Xna.Framework;

namespace Technolithic
{
    // Urgency numbers over piles and buildings, shown while the urgency action is active.
    // The default level is drawn faded, so only changed levels stand out
    public class PriorityOverlay : GameOverlay
    {
        private const float DefaultLevelAlpha = 0.5f;

        // A pile on a building tile is drawn aside, so both numbers stay readable
        private static readonly Vector2 pileOnBuildingOffset = new Vector2(6, 4);

        private readonly World _world;

        public PriorityOverlay(World world)
            : base(GameOverlayType.Priority, PriorityTool.GetIcon(InventoryPriority.MaxLevel), Localization.GetLocalizedText("urgency"))
        {
            _world = world;
        }

        public override void Render()
        {
            if (PriorityTool.ChangesBuildings)
            {
                foreach (Entity entity in GameplayScene.Instance.GetSceneBuildingEntities())
                {
                    Inventory building = PriorityTool.GetBuildingInventory(entity);

                    if (building != null)
                        DrawLevel(building.Level, GetCenter(entity.GetBuildingPlacement()));
                }
            }

            if (PriorityTool.ChangesPiles)
            {
                foreach (Inventory pile in _world.TileItems.Piles)
                {
                    if (pile.TotalItemsCount <= 0)
                        continue;

                    Vector2 center = new Vector2(pile.Tile.X + 0.5f, pile.Tile.Y + 0.5f) * Engine.TILE_SIZE;

                    if (PriorityTool.ChangesBuildings && PriorityTool.GetBuildingInventory(pile.Tile.Entity) != null)
                        center += pileOnBuildingOffset;

                    DrawLevel(pile.Level, center);
                }
            }
        }

        private static void DrawLevel(int level, Vector2 center)
        {
            MyTexture icon = PriorityTool.GetIcon(level);
            Color color = PriorityTool.GetColor(level);

            if (level == InventoryPriority.DefaultLevel)
                color *= DefaultLevelAlpha;

            icon.Draw(center, new Vector2(icon.Width / 2f, icon.Height / 2f), color);
        }

        private static Vector2 GetCenter(BuildingPlacement placement)
        {
            int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;

            foreach (TileInfo tileInfo in placement.TilesInfosList)
            {
                Tile tile = tileInfo.Tile;
                minX = System.Math.Min(minX, tile.X);
                minY = System.Math.Min(minY, tile.Y);
                maxX = System.Math.Max(maxX, tile.X);
                maxY = System.Math.Max(maxY, tile.Y);
            }

            return new Vector2(minX + maxX + 1, minY + maxY + 1) * (Engine.TILE_SIZE / 2f);
        }
    }
}
