using Steamworks;
using System;

namespace Technolithic
{
    // The Steam text input dialog. Facepunch.Steamworks has no wrapper for the floating keyboard, so the dialog is used
    public class SteamOnScreenKeyboard : IOnScreenKeyboard
    {
        private Action<string> onEntered;

        public SteamOnScreenKeyboard()
        {
            SteamUtils.OnGamepadTextInputDismissed += OnDismissed;
        }

        // A PC player in Big Picture plays with a gamepad too
        public bool IsAvailable => SteamUtils.IsRunningOnSteamDeck || SteamUtils.IsSteamInBigPictureMode;

        public void Show(string caption, string text, int charactersLimit, Action<string> onEntered)
        {
            if (SteamUtils.ShowGamepadTextInput(GamepadTextInputMode.Normal, GamepadTextInputLineMode.SingleLine,
                caption, charactersLimit, text))
            {
                this.onEntered = onEntered;
            }
        }

        private void OnDismissed(bool isSubmitted)
        {
            Action<string> callback = onEntered;
            onEntered = null;

            if (isSubmitted)
                callback?.Invoke(SteamUtils.GetEnteredGamepadText());
        }
    }
}
