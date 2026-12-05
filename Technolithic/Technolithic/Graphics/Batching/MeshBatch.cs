using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;

namespace Technolithic
{
    // Draws sprites in call order like SpriteBatch in deferred mode, but as small meshes, so a sprite can bend.
    // A draw call is made when the texture changes or the buffer is full.
    public class MeshBatch : ISpriteBatch
    {
        private const int MaxVertexCount = 8192;
        private const int MaxIndexCount = MaxVertexCount * 3 / 2;
        private const int BendSegments = 4;

        private readonly GraphicsDevice graphicsDevice;
        private readonly SpriteEffect effect;

        private readonly VertexPositionColorTexture[] vertices = new VertexPositionColorTexture[MaxVertexCount];
        private readonly short[] indices = new short[MaxIndexCount];

        private int vertexCount;
        private int indexCount;
        private Texture2D texture;

        private BlendState blendState;
        private SamplerState samplerState;
        private bool hasBegun;

        public MeshBatch(GraphicsDevice graphicsDevice)
        {
            this.graphicsDevice = graphicsDevice;
            effect = new SpriteEffect(graphicsDevice);
        }

        public void Begin(BlendState blendState, SamplerState samplerState, Matrix transform)
        {
            if (hasBegun)
                throw new InvalidOperationException("End must be called before Begin");

            this.blendState = blendState;
            this.samplerState = samplerState;
            effect.TransformMatrix = transform;
            hasBegun = true;
        }

        public void End()
        {
            Flush();

            texture = null;
            hasBegun = false;
        }

        public void Draw(Texture2D texture, Rectangle destination, Rectangle? source, Color color, float rotation, Vector2 origin, SpriteEffects effects)
        {
            Rectangle sourceRect = source ?? texture.Bounds;
            Vector2 sourceToDestination = new Vector2(
                sourceRect.Width == 0 ? 0 : (float)destination.Width / sourceRect.Width,
                sourceRect.Height == 0 ? 0 : (float)destination.Height / sourceRect.Height);

            AddQuad(texture, new Vector2(destination.X, destination.Y), -origin * sourceToDestination,
                new Vector2(destination.Width, destination.Height), sourceRect, color, rotation, effects);
        }

        public void Draw(Texture2D texture, Vector2 position, Rectangle? source, Color color, float rotation, Vector2 origin, Vector2 scale, SpriteEffects effects)
        {
            Rectangle sourceRect = source ?? texture.Bounds;

            AddQuad(texture, position, -origin * scale, new Vector2(sourceRect.Width, sourceRect.Height) * scale,
                sourceRect, color, rotation, effects);
        }

        public void DrawBent(Texture2D texture, Vector2 topLeft, Vector2 size, Rectangle source, Color color, SpriteEffects effects, float topShift)
        {
            int stripVertexCount = SpriteGeometry.GetStripVertexCount(BendSegments);
            int stripIndexCount = SpriteGeometry.GetStripIndexCount(BendSegments);

            Reserve(texture, stripVertexCount, stripIndexCount);

            SpriteGeometry.GetTexCoords(source, texture.Width, texture.Height, effects, out Vector2 texTopLeft, out Vector2 texBottomRight);
            SpriteGeometry.WriteBentStrip(vertices.AsSpan(vertexCount, stripVertexCount), topLeft, size, topShift,
                BendSegments, color, texTopLeft, texBottomRight);
            SpriteGeometry.WriteStripIndices(indices.AsSpan(indexCount, stripIndexCount), vertexCount, BendSegments);

            vertexCount += stripVertexCount;
            indexCount += stripIndexCount;
        }

        private void AddQuad(Texture2D texture, Vector2 pivot, Vector2 offset, Vector2 size, Rectangle source, Color color,
            float rotation, SpriteEffects effects)
        {
            Reserve(texture, SpriteGeometry.QuadVertexCount, SpriteGeometry.QuadIndexCount);

            SpriteGeometry.GetTexCoords(source, texture.Width, texture.Height, effects, out Vector2 texTopLeft, out Vector2 texBottomRight);
            SpriteGeometry.WriteQuad(vertices.AsSpan(vertexCount, SpriteGeometry.QuadVertexCount), pivot, offset, size,
                rotation, color, texTopLeft, texBottomRight);
            SpriteGeometry.WriteQuadIndices(indices.AsSpan(indexCount, SpriteGeometry.QuadIndexCount), vertexCount);

            vertexCount += SpriteGeometry.QuadVertexCount;
            indexCount += SpriteGeometry.QuadIndexCount;
        }

        private void Reserve(Texture2D texture, int newVertexCount, int newIndexCount)
        {
            if (hasBegun == false)
                throw new InvalidOperationException("Begin must be called before drawing");

            if (texture != this.texture
                || vertexCount + newVertexCount > MaxVertexCount
                || indexCount + newIndexCount > MaxIndexCount)
            {
                Flush();
                this.texture = texture;
            }
        }

        private void Flush()
        {
            if (indexCount == 0)
                return;

            graphicsDevice.BlendState = blendState;
            graphicsDevice.DepthStencilState = DepthStencilState.None;
            graphicsDevice.RasterizerState = RasterizerState.CullNone;
            graphicsDevice.SamplerStates[0] = samplerState;

            foreach (EffectPass pass in effect.CurrentTechnique.Passes)
            {
                pass.Apply();
                graphicsDevice.Textures[0] = texture;
                graphicsDevice.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, vertices, 0, vertexCount,
                    indices, 0, indexCount / 3, VertexPositionColorTexture.VertexDeclaration);
            }

            vertexCount = 0;
            indexCount = 0;
        }
    }
}
