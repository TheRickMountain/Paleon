using Microsoft.Xna.Framework.Input;

namespace Technolithic
{
    // The character a key types on the US keyboard layout
    public static class KeyCharacters
    {
        private const string SHIFTED_DIGITS = ")!@#$%^&*(";

        public static bool TryGet(Keys key, bool shift, out char character)
        {
            if (key >= Keys.A && key <= Keys.Z)
            {
                character = (char)((shift ? 'A' : 'a') + (key - Keys.A));
                return true;
            }

            if (key >= Keys.D0 && key <= Keys.D9)
            {
                character = shift ? SHIFTED_DIGITS[key - Keys.D0] : (char)('0' + (key - Keys.D0));
                return true;
            }

            character = key switch
            {
                Keys.Space => ' ',
                Keys.OemComma => shift ? '<' : ',',
                Keys.OemPeriod => shift ? '>' : '.',
                Keys.OemQuestion => shift ? '?' : '/',
                Keys.OemSemicolon => shift ? ':' : ';',
                Keys.OemQuotes => shift ? '"' : '\'',
                Keys.OemBackslash => shift ? '|' : '\\',
                Keys.OemOpenBrackets => shift ? '{' : '[',
                Keys.OemCloseBrackets => shift ? '}' : ']',
                Keys.OemMinus => shift ? '_' : '-',
                Keys.OemPlus => shift ? '+' : '=',
                _ => '\0'
            };

            return character != '\0';
        }
    }
}
