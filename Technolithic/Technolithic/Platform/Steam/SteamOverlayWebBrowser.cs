using Steamworks;
using System;

namespace Technolithic
{
    public class SteamOverlayWebBrowser : IWebBrowser
    {
        public void Open(Uri uri)
        {
            try
            {
                SteamFriends.OpenWebOverlay(uri.AbsoluteUri);
            }
            catch (Exception e)
            {
                Console.WriteLine(e.ToString());
            }
        }
    }
}
