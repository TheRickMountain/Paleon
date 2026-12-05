using Newtonsoft.Json;
using System.IO;
using System.Text.RegularExpressions;

namespace Technolithic
{
    // One block of a tooltip in tooltips.json: either text or a picture
    public class TooltipBlockData
    {
        private static readonly Regex hexColor = new Regex("^#([0-9a-fA-F]{6}|[0-9a-fA-F]{8})$");

        // Localization key
        [JsonProperty("text")]
        public string Text { get; set; }

        // Text color, e.g. "#919090" for descriptions
        [JsonProperty("color")]
        public string Color { get; set; }

        // Sprite name; a strip of frames goes left to right
        [JsonProperty("picture")]
        public string Picture { get; set; }

        [JsonProperty("frames")]
        public int Frames { get; set; } = 1;

        [JsonProperty("fps")]
        public float FramesPerSecond { get; set; }

        public void Validate(string where)
        {
            if ((Text == null) == (Picture == null))
                throw new InvalidDataException($"{where}: needs either \"text\" or \"picture\"");

            if (Color != null && (Text == null || hexColor.IsMatch(Color) == false))
                throw new InvalidDataException($"{where}: \"color\" is a text color like \"#919090\"");

            if (Frames < 1)
                throw new InvalidDataException($"{where}: \"frames\" is at least 1");

            if (FramesPerSecond < 0 || (Frames > 1 && FramesPerSecond == 0))
                throw new InvalidDataException($"{where}: a picture with several frames needs \"fps\" above 0");
        }

        public TooltipBlock CreateBlock()
        {
            if (Picture != null)
                return new TooltipPicture(ResourceManager.GetTexture(Picture), Frames, FramesPerSecond);

            string text = Localization.GetLocalizedText(Text);

            return new TooltipText(Color == null ? text : $"/c[{Color}]{text}/cd");
        }
    }
}
