using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Technolithic
{
    // Where textures are drawn: MonoGame's SpriteBatch or MeshBatch. Origin is in source pixels, like in SpriteBatch.
    public interface ISpriteBatch
    {
        void Draw(Texture2D texture, Rectangle destination, Rectangle? source, Color color, float rotation, Vector2 origin, SpriteEffects effects);

        void Draw(Texture2D texture, Vector2 position, Rectangle? source, Color color, float rotation, Vector2 origin, Vector2 scale, SpriteEffects effects);

        // The bottom edge stays in place, the top edge moves sideways by topShift pixels
        void DrawBent(Texture2D texture, Vector2 topLeft, Vector2 size, Rectangle source, Color color, SpriteEffects effects, float topShift);
    }
}
