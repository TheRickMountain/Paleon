using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;

namespace Technolithic
{
    // Where a tooltip and its blocks go on the screen; knows nothing about drawing
    public static class TooltipLayout
    {
        public const int CursorOffset = 10;
        public const int Padding = 8;
        public const int BlockGap = 6;

        // Pictures are pixel art drawn at the size of the UI icons (16 -> 32)
        public const int PictureScale = 2;

        // Blocks go top to bottom, the tooltip to the bottom right of the cursor;
        // near the right or bottom edge of the screen it goes to the other side of the cursor
        public static Rectangle Arrange(IReadOnlyList<Point> blockSizes, Point cursor, Point screen, List<Point> blockPositions)
        {
            int contentWidth = 0;
            int contentHeight = 0;

            for (int i = 0; i < blockSizes.Count; i++)
            {
                contentWidth = Math.Max(contentWidth, blockSizes[i].X);
                contentHeight += blockSizes[i].Y;
            }

            if (blockSizes.Count > 1)
                contentHeight += BlockGap * (blockSizes.Count - 1);

            int width = contentWidth + Padding * 2;
            int height = contentHeight + Padding * 2;

            int x = cursor.X + CursorOffset;
            int y = cursor.Y + CursorOffset;

            if (x + width > screen.X)
                x = cursor.X - width - CursorOffset;

            if (y + height > screen.Y)
                y = cursor.Y - height - CursorOffset;

            blockPositions.Clear();

            int blockY = y + Padding;
            for (int i = 0; i < blockSizes.Count; i++)
            {
                blockPositions.Add(new Point(x + Padding, blockY));
                blockY += blockSizes[i].Y + BlockGap;
            }

            return new Rectangle(x, y, width, height);
        }
    }
}
