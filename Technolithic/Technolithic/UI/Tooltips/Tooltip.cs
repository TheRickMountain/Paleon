using System.Collections.Generic;

namespace Technolithic
{
    // A tooltip made of blocks drawn top to bottom: text and pictures
    public class Tooltip
    {
        private readonly List<TooltipBlock> blocks = new List<TooltipBlock>();

        public IReadOnlyList<TooltipBlock> Blocks => blocks;

        public Tooltip Add(TooltipBlock block)
        {
            blocks.Add(block);
            return this;
        }

        public Tooltip AddRange(IEnumerable<TooltipBlock> newBlocks)
        {
            blocks.AddRange(newBlocks);
            return this;
        }

        public Tooltip AddText(string text)
        {
            return Add(new TooltipText(text));
        }

        public Tooltip AddPicture(MyTexture texture, int frameCount = 1, float framesPerSecond = 0)
        {
            return Add(new TooltipPicture(texture, frameCount, framesPerSecond));
        }
    }

    public abstract class TooltipBlock
    {
    }

    // Rich text with the same markup as string tooltips (/c[#919090] ... /cd)
    public class TooltipText : TooltipBlock
    {
        public string Text { get; set; }

        public TooltipText(string text)
        {
            Text = text;
        }
    }
}
