using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Technolithic
{
    // SpriteBatch only draws rectangles, so bent sprites are drawn straight
    public class SpriteBatchAdapter : ISpriteBatch
    {
        private readonly SpriteBatch spriteBatch;

        public SpriteBatchAdapter(SpriteBatch spriteBatch)
        {
            this.spriteBatch = spriteBatch;
        }

        public void Draw(Texture2D texture, Rectangle destination, Rectangle? source, Color color, float rotation, Vector2 origin, SpriteEffects effects)
        {
            spriteBatch.Draw(texture, destination, source, color, rotation, origin, effects, 0);
        }

        public void Draw(Texture2D texture, Vector2 position, Rectangle? source, Color color, float rotation, Vector2 origin, Vector2 scale, SpriteEffects effects)
        {
            spriteBatch.Draw(texture, position, source, color, rotation, origin, scale, effects, 0);
        }

        public void DrawBent(Texture2D texture, Vector2 topLeft, Vector2 size, Rectangle source, Color color, SpriteEffects effects, float topShift)
        {
            Vector2 scale = new Vector2(size.X / source.Width, size.Y / source.Height);

            spriteBatch.Draw(texture, topLeft, source, color, 0, Vector2.Zero, scale, effects, 0);
        }
    }
}
