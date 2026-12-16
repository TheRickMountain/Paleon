using System;

namespace Technolithic
{
    // A keyboard of the platform for players without a physical one, like on Steam Deck
    public interface IOnScreenKeyboard
    {
        bool IsAvailable { get; }

        // onEntered gets the text when the player confirms it; a cancelled input calls nothing
        void Show(string caption, string text, int charactersLimit, Action<string> onEntered);
    }
}
