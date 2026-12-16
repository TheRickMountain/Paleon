using System;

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

            PlatformServices.WebBrowser.Open(uri);
        }
    }
}
