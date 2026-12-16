//  m o n O c l e
//
//   e n g i n e
//
//
//Copyright (c) 2012 - 2014 Matt Thorson
//
//Permission is hereby granted, free of charge, to any person obtaining a copy
//of this software and associated documentation files (the "Software"), to deal
//in the Software without restriction, including without limitation the rights
//to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
//copies of the Software, and to permit persons to whom the Software is
//furnished to do so, subject to the following conditions:
//
//The above copyright notice and this permission notice shall be included in
//all copies or substantial portions of the Software.
//
//THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
//IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
//FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
//AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
//LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
//OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
//THE SOFTWARE.

using FontStashSharp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System.IO;

namespace Technolithic
{
    public static class RenderManager
    {
        public static SpriteBatch SpriteBatch { get; private set; }

        // Where MyTexture and the shapes below draw: SpriteBatch, or MeshBatch between BeginMeshBatch and EndMeshBatch
        public static ISpriteBatch Batch { get; private set; }

        private static SpriteBatchAdapter spriteBatchAdapter;
        private static MeshBatch meshBatch;

        public static MainCamera MainCamera { get; private set; }

        public static SpriteFontBase StashDefaultFont { get; private set; }
        public static SpriteFontBase StashOutlinedFont { get; private set; }

        public static SpriteFontBase StashGameFont { get; private set; }

        private static StaticSpriteFont defaultFont;

        public static MyTexture Pixel { get; private set; }

        private static Rectangle rect;

        public static void Initialize(GraphicsDevice graphicsDevice)
        {
            SpriteBatch = new SpriteBatch(graphicsDevice);
            spriteBatchAdapter = new SpriteBatchAdapter(SpriteBatch);
            meshBatch = new MeshBatch(graphicsDevice);
            Batch = spriteBatchAdapter;
            MainCamera = new MainCamera();
            Pixel = new MyTexture(1, 1, Color.White);

            StashDefaultFont = defaultFont = LoadBMFont("default.fnt", graphicsDevice);
            StashOutlinedFont = LoadBMFont("outlined.fnt", graphicsDevice);
            StashGameFont = LoadBMFont("default_1.fnt", graphicsDevice);
        }

        // UI text and creature names: the default and outlined fonts have the same characters
        public static bool HasTextGlyph(char character)
        {
            return defaultFont.Glyphs.ContainsKey(character);
        }

        private static StaticSpriteFont LoadBMFont(string fntFileName, GraphicsDevice graphicsDevice)
        {
            string fntData = File.ReadAllText(Path.Combine(Engine.ContentDirectory, "Fonts", fntFileName));

            // Page paths inside .fnt files are relative to the game directory.
            return StaticSpriteFont.FromBMFont(fntData,
                pagePath => File.OpenRead(Path.Combine(Engine.AssemblyDirectory, pagePath)), graphicsDevice);
        }

        public static void BeginMeshBatch(BlendState blendState, SamplerState samplerState, Matrix transform)
        {
            meshBatch.Begin(blendState, samplerState, transform);
            Batch = meshBatch;
        }

        public static void EndMeshBatch()
        {
            meshBatch.End();
            Batch = spriteBatchAdapter;
        }

        private static void DrawPixel(Rectangle destination, Color color)
        {
            Batch.Draw(Pixel.Texture, destination, Pixel.ClipRect, color, 0, Vector2.Zero, SpriteEffects.None);
        }

        public static void Rect(float x, float y, float width, float height, Color color)
        {
            rect.X = (int)x;
            rect.Y = (int)y;
            rect.Width = (int)width;
            rect.Height = (int)height;
            DrawPixel(rect, color);
        }

        public static void Rect(Rectangle inRect, Color color)
        {
            rect.X = inRect.X;
            rect.Y = inRect.Y;
            rect.Width = inRect.Width;
            rect.Height = inRect.Height;
            DrawPixel(rect, color);
        }

        #region Hollow Rect

        public static void BorderRect(float x, float y, float width, float height, Color color)
        {
            rect.X = (int)x;
            rect.Y = (int)y;
            rect.Width = (int)width;

            rect.Height = 1;

            DrawPixel(rect, color * 0.8f);

            rect.Y += (int)height - 1;

            DrawPixel(rect, color);

            rect.Y -= (int)height - 1;
            rect.Width = 1;
            rect.Height = (int)height;

            DrawPixel(rect, color * 0.8f);

            rect.X += (int)width - 1;

            DrawPixel(rect, color);
        }

        public static void BorderRect(Rectangle rect, Color color)
        {
            BorderRect(rect.X, rect.Y, rect.Width, rect.Height, color);
        }

        public static void HollowRect(float x, float y, float width, float height, Color color)
        {
            rect.X = (int)x;
            rect.Y = (int)y;
            rect.Width = (int)width;
            rect.Height = (int)height;

            DrawPixel(rect, color * 0.2f);

            rect.Height = 1;

            DrawPixel(rect, color * 0.8f);

            rect.Y += (int)height - 1;

            DrawPixel(rect, color);

            rect.Y -= (int)height - 1;
            rect.Width = 1;
            rect.Height = (int)height;

            DrawPixel(rect, color * 0.8f);

            rect.X += (int)width - 1;

            DrawPixel(rect, color);
        }

        public static void HollowRect(Vector2 position, float width, float height, Color color)
        {
            HollowRect(position.X, position.Y, width, height, color);
        }

        public static void HollowRect(Rectangle rect, Color color)
        {
            HollowRect(rect.X, rect.Y, rect.Width, rect.Height, color);
        }

        #endregion

        #region Circle

        public static void Circle(Vector2 position, float radius, Color color, int resolution)
        {
            Vector2 last = Vector2.UnitX * radius;
            Vector2 lastP = last.Perpendicular();
            for (int i = 1; i <= resolution; i++)
            {
                Vector2 at = Utils.AngleToVector(i * MathHelper.PiOver2 / resolution, radius);
                Vector2 atP = at.Perpendicular();

                Line(position + last, position + at, color);
                Line(position - last, position - at, color);
                Line(position + lastP, position + atP, color);
                Line(position - lastP, position - atP, color);

                last = at;
                lastP = atP;
            }
        }

        public static void Circle(float x, float y, float radius, Color color, int resolution)
        {
            Circle(new Vector2(x, y), radius, color, resolution);
        }

        public static void Circle(Vector2 position, float radius, Color color, float thickness, int resolution)
        {
            Vector2 last = Vector2.UnitX * radius;
            Vector2 lastP = last.Perpendicular();
            for (int i = 1; i <= resolution; i++)
            {
                Vector2 at = Utils.AngleToVector(i * MathHelper.PiOver2 / resolution, radius);
                Vector2 atP = at.Perpendicular();

                Line(position + last, position + at, color, thickness);
                Line(position - last, position - at, color, thickness);
                Line(position + lastP, position + atP, color, thickness);
                Line(position - lastP, position - atP, color, thickness);

                last = at;
                lastP = atP;
            }
        }

        public static void Circle(float x, float y, float radius, Color color, float thickness, int resolution)
        {
            Circle(new Vector2(x, y), radius, color, thickness, resolution);
        }

        #endregion

        #region Line

        public static void Line(Vector2 start, Vector2 end, Color color)
        {
            LineAngle(start, Utils.Angle(start, end), Vector2.Distance(start, end), color);
        }

        public static void Line(Vector2 start, Vector2 end, Color color, float thickness)
        {
            LineAngle(start, Utils.Angle(start, end), Vector2.Distance(start, end), color, thickness);
        }

        public static void Line(float x1, float y1, float x2, float y2, Color color)
        {
            Line(new Vector2(x1, y1), new Vector2(x2, y2), color);
        }

        public static void Line(float x1, float y1, float x2, float y2, Color color, float thickness)
        {
            Line(new Vector2(x1, y1), new Vector2(x2, y2), color, thickness);
        }

        #endregion

        #region Line Angle

        public static void LineAngle(Vector2 start, float angle, float length, Color color)
        {
            Batch.Draw(Pixel.Texture, start, Pixel.ClipRect, color, angle, Vector2.Zero, new Vector2(length, 1), SpriteEffects.None);
        }

        public static void LineAngle(Vector2 start, float angle, float length, Color color, float thickness)
        {
            Batch.Draw(Pixel.Texture, start, Pixel.ClipRect, color, angle, new Vector2(0, .5f), new Vector2(length, thickness), SpriteEffects.None);
        }

        public static void LineAngle(float startX, float startY, float angle, float length, Color color)
        {
            LineAngle(new Vector2(startX, startY), angle, length, color);
        }

        #endregion

    }
}
