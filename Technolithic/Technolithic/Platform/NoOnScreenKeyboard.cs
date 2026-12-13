using System;

namespace Technolithic
{
    public class NoOnScreenKeyboard : IOnScreenKeyboard
    {
        public bool IsAvailable => false;

        public void Show(string caption, string text, int charactersLimit, Action<string> onEntered)
        {
        }
    }
}
