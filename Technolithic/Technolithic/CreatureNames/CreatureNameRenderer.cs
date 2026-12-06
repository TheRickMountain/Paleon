using FontStashSharp;
using Microsoft.Xna.Framework;
using System;

namespace Technolithic
{
    // Draws in world coordinates after the lighting, so the names stay readable at night
    public class CreatureNameRenderer
    {
        private readonly Layer creatureLayer;
        private readonly CreatureNameSettings settings;

        public CreatureNameRenderer(Layer creatureLayer, CreatureNameSettings settings)
        {
            this.creatureLayer = creatureLayer;
            this.settings = settings;
        }

        public void Render()
        {
            MainCamera camera = RenderManager.MainCamera;

            if (GameSettings.ShowCreatureNames == false || CreatureNameRules.IsCameraCloseEnough(camera.Zoom, settings) == false)
                return;

            Rectangle viewport = camera.GetViewport();

            foreach (Entity entity in creatureLayer.Entities)
            {
                if (entity.Visible == false || entity.IsRemoved)
                    continue;

                CreatureCmp creature = entity.Get<CreatureCmp>();

                if (creature == null || creature.IsDead)
                    continue;

                if (CreatureNameRules.HasShownName(creature.CreatureType, creature.IsDomesticated, creature.HasCustomName))
                {
                    RenderName(creature.Name, creature.FeetPosition, viewport);
                }
            }
        }

        private void RenderName(string name, Vector2 feetPosition, Rectangle viewport)
        {
            SpriteFontBase font = RenderManager.StashOutlinedFont;
            Vector2 size = font.MeasureString(name) * settings.FontScale;
            Vector2 position = new Vector2(MathF.Round(feetPosition.X - size.X / 2), MathF.Round(feetPosition.Y + settings.OffsetY));

            Rectangle bounds = new Rectangle((int)position.X, (int)position.Y, (int)MathF.Ceiling(size.X), (int)MathF.Ceiling(size.Y));

            if (viewport.Intersects(bounds) == false)
                return;

            font.DrawText(RenderManager.SpriteBatch, name, position, Color.White, scale: new Vector2(settings.FontScale));
        }
    }
}
