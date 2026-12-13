using Steamworks;
using System;
using System.Diagnostics;

namespace Technolithic
{
    public static class UrlOpener
    {
        public static bool TryGetWebUri(string url, out Uri uri)
        {
            return Uri.TryCreate(url, UriKind.Absolute, out uri) && uri.Scheme == Uri.UriSchemeHttps;
        }

        public static void Open(string url)
        {
            if (!TryGetWebUri(url, out Uri uri)) return;

            try
            {
                // Steam Deck game mode has no desktop to show a browser window on, so the Steam overlay is used there
                if (SteamClient.IsValid && SteamUtils.IsRunningOnSteamDeck)
                    SteamFriends.OpenWebOverlay(uri.AbsoluteUri);
                else
                    Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
            }
            catch (Exception e)
            {
                Console.WriteLine(e.ToString());
            }
        }
    }
}
