using System;
using System.Text;

namespace Technolithic
{
    // Which characters a text field accepts, typed on a keyboard or on the on-screen keyboard
    public class TextInputRules
    {
        // Kept out of names by default: world and save names become folder and file names
        private const string SIGNS = "!@#$%^&*()<,>.?/:;\"'|\\{[}]_+=";

        public int CharactersLimit { get; set; } = 20;
        public bool AllowIllegalSigns { get; set; } = false;

        // A character the font has no glyph for would be invisible
        public Func<char, bool> CanRender { get; set; } = character => true;

        public bool IsAllowed(char character)
        {
            if (CanRender(character) == false)
                return false;

            if (char.IsLetterOrDigit(character) || character == ' ' || character == '-')
                return true;

            return AllowIllegalSigns && SIGNS.IndexOf(character) >= 0;
        }

        public bool CanAppend(string text, char character)
        {
            return text.Length < CharactersLimit && IsAllowed(character);
        }

        // Drops what the field doesn't accept and cuts the rest to the limit
        public string Apply(string text)
        {
            if (string.IsNullOrEmpty(text))
                return "";

            StringBuilder result = new StringBuilder(text.Length);

            foreach (char character in text.Normalize(NormalizationForm.FormC))
            {
                if (result.Length >= CharactersLimit)
                    break;

                if (IsAllowed(character))
                    result.Append(character);
            }

            return result.ToString();
        }
    }
}
