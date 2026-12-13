using Steamworks;

namespace Technolithic
{
    public static class SteamPlatform
    {
        // Steam Deck game mode has no desktop: no file manager, and a browser window would open behind the game
        public static void Configure()
        {
            PlatformServices.OnScreenKeyboard = new SteamOnScreenKeyboard();

            if (SteamUtils.IsRunningOnSteamDeck)
            {
                PlatformServices.FileBrowser = new NoFileBrowser();
                PlatformServices.WebBrowser = new SteamOverlayWebBrowser();
            }
        }
    }
}
