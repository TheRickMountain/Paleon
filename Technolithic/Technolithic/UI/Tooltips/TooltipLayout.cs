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
        public const int StackGap = 4;

        // Pictures are pixel art drawn at the size of the UI icons (16 -> 32)
        public const int PictureScale = 2;

        // Blocks go top to bottom, the tooltip to the bottom right of the cursor;
        // near the right or bottom edge of the screen it goes to the other side of the cursor
        public static Rectangle Arrange(IReadOnlyList<Point> blockSizes, Point cursor, Point screen, List<Point> blockPositions)
        {
            List<Rectangle> windows = new List<Rectangle>(1);

            ArrangeStack(blockSizes, new[] { blockSizes.Count }, cursor, screen, blockPositions, windows);

            return windows[0];
        }

        // Several tooltips in separate windows, top to bottom; the stack is placed next to the cursor as one tooltip.
        // blockCounts: how many of the blocks each tooltip has, in order.
        public static void ArrangeStack(IReadOnlyList<Point> blockSizes, IReadOnlyList<int> blockCounts, Point cursor, Point screen,
            List<Point> blockPositions, List<Rectangle> windows)
        {
            blockPositions.Clear();
            windows.Clear();

            int stackWidth = 0;
            int stackHeight = 0;
            int firstBlock = 0;

            for (int i = 0; i < blockCounts.Count; i++)
            {
                Point size = MeasureWindow(blockSizes, firstBlock, blockCounts[i]);
                windows.Add(new Rectangle(0, 0, size.X, size.Y));

                stackWidth = Math.Max(stackWidth, size.X);
                stackHeight += size.Y + (i > 0 ? StackGap : 0);
                firstBlock += blockCounts[i];
            }

            int x = cursor.X + CursorOffset;
            int y = cursor.Y + CursorOffset;
            bool leftOfCursor = x + stackWidth > screen.X;

            if (leftOfCursor)
                x = cursor.X - stackWidth - CursorOffset;

            if (y + stackHeight > screen.Y)
                y = cursor.Y - stackHeight - CursorOffset;

            firstBlock = 0;

            for (int i = 0; i < windows.Count; i++)
            {
                Rectangle window = windows[i];

                // On the left of the cursor narrow windows lean to it, like a single tooltip would.
                window.X = leftOfCursor ? x + stackWidth - window.Width : x;
                window.Y = y;
                windows[i] = window;

                int blockY = window.Y + Padding;
                for (int block = firstBlock; block < firstBlock + blockCounts[i]; block++)
                {
                    blockPositions.Add(new Point(window.X + Padding, blockY));
                    blockY += blockSizes[block].Y + BlockGap;
                }

                y += window.Height + StackGap;
                firstBlock += blockCounts[i];
            }
        }

        private static Point MeasureWindow(IReadOnlyList<Point> blockSizes, int firstBlock, int blockCount)
        {
            int contentWidth = 0;
            int contentHeight = 0;

            for (int i = firstBlock; i < firstBlock + blockCount; i++)
            {
                contentWidth = Math.Max(contentWidth, blockSizes[i].X);
                contentHeight += blockSizes[i].Y;
            }

            if (blockCount > 1)
                contentHeight += BlockGap * (blockCount - 1);

            return new Point(contentWidth + Padding * 2, contentHeight + Padding * 2);
        }
    }
}
