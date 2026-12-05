using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;

namespace Technolithic
{
    // Vertices and indices of sprite meshes. Corner order and texture coordinates follow SpriteBatch,
    // so sprites look the same whichever batch draws them.
    public static class SpriteGeometry
    {
        public const int QuadVertexCount = 4;
        public const int QuadIndexCount = 6;

        public static int GetStripVertexCount(int segments) => (segments + 1) * 2;

        public static int GetStripIndexCount(int segments) => segments * QuadIndexCount;

        public static void GetTexCoords(Rectangle source, int textureWidth, int textureHeight, SpriteEffects effects,
            out Vector2 topLeft, out Vector2 bottomRight)
        {
            float texelWidth = 1f / textureWidth;
            float texelHeight = 1f / textureHeight;

            topLeft = new Vector2(source.Left * texelWidth, source.Top * texelHeight);
            bottomRight = new Vector2(source.Right * texelWidth, source.Bottom * texelHeight);

            if ((effects & SpriteEffects.FlipHorizontally) != 0)
                (topLeft.X, bottomRight.X) = (bottomRight.X, topLeft.X);

            if ((effects & SpriteEffects.FlipVertically) != 0)
                (topLeft.Y, bottomRight.Y) = (bottomRight.Y, topLeft.Y);
        }

        // The quad is rotated around pivot; offset is its top left corner relative to the pivot before rotation
        public static void WriteQuad(Span<VertexPositionColorTexture> vertices, Vector2 pivot, Vector2 offset, Vector2 size,
            float rotation, Color color, Vector2 texTopLeft, Vector2 texBottomRight)
        {
            float sin = rotation == 0 ? 0 : MathF.Sin(rotation);
            float cos = rotation == 0 ? 1 : MathF.Cos(rotation);

            float left = offset.X;
            float top = offset.Y;
            float right = offset.X + size.X;
            float bottom = offset.Y + size.Y;

            vertices[0] = CreateCorner(pivot, left, top, sin, cos, color, texTopLeft.X, texTopLeft.Y);
            vertices[1] = CreateCorner(pivot, right, top, sin, cos, color, texBottomRight.X, texTopLeft.Y);
            vertices[2] = CreateCorner(pivot, left, bottom, sin, cos, color, texTopLeft.X, texBottomRight.Y);
            vertices[3] = CreateCorner(pivot, right, bottom, sin, cos, color, texBottomRight.X, texBottomRight.Y);
        }

        public static void WriteQuadIndices(Span<short> indices, int firstVertex)
        {
            indices[0] = (short)firstVertex;
            indices[1] = (short)(firstVertex + 1);
            indices[2] = (short)(firstVertex + 2);
            indices[3] = (short)(firstVertex + 1);
            indices[4] = (short)(firstVertex + 3);
            indices[5] = (short)(firstVertex + 2);
        }

        // Rows of vertex pairs from top to bottom. The shift grows with the squared height above the bottom,
        // so the base stays upright and the top bends the most.
        public static void WriteBentStrip(Span<VertexPositionColorTexture> vertices, Vector2 topLeft, Vector2 size, float topShift,
            int segments, Color color, Vector2 texTopLeft, Vector2 texBottomRight)
        {
            for (int row = 0; row <= segments; row++)
            {
                float down = (float)row / segments;
                float height = 1 - down;

                float left = topLeft.X + topShift * height * height;
                float y = topLeft.Y + size.Y * down;
                float v = MathHelper.Lerp(texTopLeft.Y, texBottomRight.Y, down);

                vertices[row * 2] = new VertexPositionColorTexture(new Vector3(left, y, 0), color, new Vector2(texTopLeft.X, v));
                vertices[row * 2 + 1] = new VertexPositionColorTexture(new Vector3(left + size.X, y, 0), color, new Vector2(texBottomRight.X, v));
            }
        }

        // Every segment of a strip is a quad made of two neighboring rows
        public static void WriteStripIndices(Span<short> indices, int firstVertex, int segments)
        {
            for (int segment = 0; segment < segments; segment++)
                WriteQuadIndices(indices.Slice(segment * QuadIndexCount), firstVertex + segment * 2);
        }

        private static VertexPositionColorTexture CreateCorner(Vector2 pivot, float x, float y, float sin, float cos,
            Color color, float u, float v)
        {
            Vector3 position = new Vector3(pivot.X + x * cos - y * sin, pivot.Y + x * sin + y * cos, 0);

            return new VertexPositionColorTexture(position, color, new Vector2(u, v));
        }
    }
}
