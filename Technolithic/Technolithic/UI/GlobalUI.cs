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
        private static MImage tooltipsBackground;

        // Nodes for the blocks of the shown tooltip; the lists only grow, so showing a tooltip allocates nothing
        private static readonly List<RichTextUI> tooltipTexts = new List<RichTextUI>();
        private static readonly List<MImage> tooltipPictures = new List<MImage>();
        private static readonly List<MNode> tooltipBlockNodes = new List<MNode>();
        private static readonly List<Point> tooltipBlockSizes = new List<Point>();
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

            tooltipsBackground = new MImage(null);
            tooltipsBackground.Active = false;
            tooltipsBackground.Texture = RenderManager.Pixel;
            tooltipsBackground.Color = Color.Black * 0.9f;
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
            tooltipsBackground.Render();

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
            HideTooltip();

            if (tooltip != shownTooltip)
            {
                shownTooltip = tooltip;
                tooltipShownSeconds = 0;
            }

            isTooltipShown = true;

            int? wrapWidth = GetWrapWidth(tooltip);
            int textCount = 0;
            int pictureCount = 0;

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

            Rectangle background = TooltipLayout.Arrange(tooltipBlockSizes, cursor, new Point(Engine.Width, Engine.Height),
                tooltipBlockPositions);

            tooltipsBackground.X = background.X;
            tooltipsBackground.Y = background.Y;
            tooltipsBackground.Width = background.Width;
            tooltipsBackground.Height = background.Height;
            tooltipsBackground.Active = true;

            for (int i = 0; i < tooltipBlockNodes.Count; i++)
            {
                tooltipBlockNodes[i].X = tooltipBlockPositions[i].X;
                tooltipBlockNodes[i].Y = tooltipBlockPositions[i].Y;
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

        private static void HideTooltip()
        {
            tooltipsBackground.Active = false;

            for (int i = 0; i < tooltipBlockNodes.Count; i++)
            {
                tooltipBlockNodes[i].Active = false;
            }

            tooltipBlockNodes.Clear();
            tooltipBlockSizes.Clear();
        }

    }
}
