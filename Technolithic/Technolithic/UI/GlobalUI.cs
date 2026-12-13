using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Technolithic
{
    public class GlobalUI
    {

        private static MSliderBar actionProgressSlider;

        // Nodes for the windows and blocks of the shown tooltips; the lists only grow, so showing tooltips allocates nothing
        private static readonly List<MImage> tooltipBackgrounds = new List<MImage>();
        private static readonly List<RichTextUI> tooltipTexts = new List<RichTextUI>();
        private static readonly List<MImage> tooltipPictures = new List<MImage>();
        private static readonly List<MNode> tooltipBlockNodes = new List<MNode>();
        private static readonly List<Point> tooltipBlockSizes = new List<Point>();
        private static readonly List<int> tooltipBlockCounts = new List<int>();
        private static readonly List<Rectangle> tooltipWindows = new List<Rectangle>();
        private static readonly Tooltip[] singleTooltip = new Tooltip[1];
        private static readonly List<Point> tooltipBlockPositions = new List<Point>();

        private static readonly TooltipText stringTooltipText = new TooltipText("");
        private static readonly Tooltip stringTooltip = new Tooltip().Add(stringTooltipText);

        // Real time, so pictures keep playing while the game is paused
        private static Tooltip shownTooltip;
        private static double tooltipShownSeconds;
        private static bool isTooltipShown;

        public static void Initialize()
        {
            actionProgressSlider = new MSliderBar(null, 100, 16);
            actionProgressSlider.CheckInput = false;
            actionProgressSlider.ShowDragger = false;
            actionProgressSlider.Active = false;
            actionProgressSlider.MaxValue = 100;
            actionProgressSlider.CurrentValue = 0;
        }

        public static void Update()
        {
            actionProgressSlider.Active = false;

            if (isTooltipShown)
            {
                tooltipShownSeconds += Engine.DeltaTime;
            }
            else
            {
                shownTooltip = null;
                tooltipShownSeconds = 0;
            }

            isTooltipShown = false;
            HideTooltip();
        }

        public static void Render()
        {
            actionProgressSlider.Render();

            for (int i = 0; i < tooltipBackgrounds.Count; i++)
            {
                tooltipBackgrounds[i].Render();
            }

            for (int i = 0; i < tooltipBlockNodes.Count; i++)
            {
                tooltipBlockNodes[i].Render();
            }
        }

        public static void ShowActionProgressSlider(int x, int y, Color color, int maxValue, int currentValue)
        {
            actionProgressSlider.X = x;
            actionProgressSlider.Y = y;
            actionProgressSlider.FrontColor = color;
            actionProgressSlider.MaxValue = maxValue;
            actionProgressSlider.CurrentValue = currentValue;
            actionProgressSlider.Active = true;
        }

        public static void ShowTooltips(string text)
        {
            if(string.IsNullOrEmpty(text))
            {
                text = "???";
            }

            stringTooltipText.Text = text;

            ShowTooltip(stringTooltip);
        }

        public static void ShowTooltip(Tooltip tooltip)
        {
            ShowTooltip(tooltip, new Point(MInput.Mouse.X, MInput.Mouse.Y));
        }

        public static void ShowTooltip(Tooltip tooltip, Point cursor)
        {
            singleTooltip[0] = tooltip;

            ShowTooltipStack(singleTooltip, cursor);
        }

        // Several tooltips in separate windows, top to bottom.
        public static void ShowTooltipStack(IReadOnlyList<Tooltip> tooltips)
        {
            ShowTooltipStack(tooltips, new Point(MInput.Mouse.X, MInput.Mouse.Y));
        }

        public static void ShowTooltipStack(IReadOnlyList<Tooltip> tooltips, Point cursor)
        {
            HideTooltip();

            if (tooltips.Count == 0)
                return;

            if (tooltips[0] != shownTooltip)
            {
                shownTooltip = tooltips[0];
                tooltipShownSeconds = 0;
            }

            isTooltipShown = true;

            int textCount = 0;
            int pictureCount = 0;

            for (int i = 0; i < tooltips.Count; i++)
            {
                int blocksBefore = tooltipBlockNodes.Count;

                AddTooltipBlocks(tooltips[i], ref textCount, ref pictureCount);

                tooltipBlockCounts.Add(tooltipBlockNodes.Count - blocksBefore);
            }

            TooltipLayout.ArrangeStack(tooltipBlockSizes, tooltipBlockCounts, cursor, new Point(Engine.Width, Engine.Height),
                tooltipBlockPositions, tooltipWindows);

            for (int i = 0; i < tooltipWindows.Count; i++)
            {
                Rectangle window = tooltipWindows[i];
                MImage background = GetTooltipBackground(i);

                background.X = window.X;
                background.Y = window.Y;
                background.Width = window.Width;
                background.Height = window.Height;
                background.Active = true;
            }

            for (int i = 0; i < tooltipBlockNodes.Count; i++)
            {
                tooltipBlockNodes[i].X = tooltipBlockPositions[i].X;
                tooltipBlockNodes[i].Y = tooltipBlockPositions[i].Y;
            }
        }

        private static void AddTooltipBlocks(Tooltip tooltip, ref int textCount, ref int pictureCount)
        {
            int? wrapWidth = GetWrapWidth(tooltip);

            for (int i = 0; i < tooltip.Blocks.Count; i++)
            {
                switch (tooltip.Blocks[i])
                {
                    case TooltipText textBlock:
                        RichTextUI text = GetTooltipText(textCount++);
                        text.WrapWidth = wrapWidth;
                        text.Text = textBlock.Text ?? "";

                        AddTooltipBlock(text, new Point(text.TextWidth, text.TextHeight));
                        break;

                    case TooltipPicture pictureBlock:
                        MImage picture = GetTooltipPicture(pictureCount++);
                        picture.Texture = pictureBlock.GetFrame(tooltipShownSeconds);
                        picture.Width = pictureBlock.FrameWidth * TooltipLayout.PictureScale;
                        picture.Height = pictureBlock.FrameHeight * TooltipLayout.PictureScale;

                        AddTooltipBlock(picture, new Point(picture.Width, picture.Height));
                        break;
                }
            }
        }

        // Text in a tooltip with pictures wraps to the widest picture
        private static int? GetWrapWidth(Tooltip tooltip)
        {
            int widest = 0;

            for (int i = 0; i < tooltip.Blocks.Count; i++)
            {
                if (tooltip.Blocks[i] is TooltipPicture picture)
                    widest = Math.Max(widest, picture.FrameWidth * TooltipLayout.PictureScale);
            }

            return widest > 0 ? widest : null;
        }

        private static void AddTooltipBlock(MNode node, Point size)
        {
            node.Active = true;
            tooltipBlockNodes.Add(node);
            tooltipBlockSizes.Add(size);
        }

        private static RichTextUI GetTooltipText(int index)
        {
            if (index == tooltipTexts.Count)
                tooltipTexts.Add(new RichTextUI(null));

            return tooltipTexts[index];
        }

        private static MImage GetTooltipPicture(int index)
        {
            if (index == tooltipPictures.Count)
                tooltipPictures.Add(new MImage(null));

            return tooltipPictures[index];
        }

        private static MImage GetTooltipBackground(int index)
        {
            if (index == tooltipBackgrounds.Count)
            {
                MImage background = new MImage(null);
                background.Texture = RenderManager.Pixel;
                background.Color = Color.Black * 0.9f;

                tooltipBackgrounds.Add(background);
            }

            return tooltipBackgrounds[index];
        }

        private static void HideTooltip()
        {
            for (int i = 0; i < tooltipBackgrounds.Count; i++)
            {
                tooltipBackgrounds[i].Active = false;
            }

            for (int i = 0; i < tooltipBlockNodes.Count; i++)
            {
                tooltipBlockNodes[i].Active = false;
            }

            tooltipBlockNodes.Clear();
            tooltipBlockSizes.Clear();
            tooltipBlockCounts.Clear();
        }

    }
}
