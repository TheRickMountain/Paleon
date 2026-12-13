using System;
using System.Diagnostics;

namespace Technolithic
{
    public class SystemWebBrowser : IWebBrowser
    {
        public void Open(Uri uri)
        {
            try
            {
                Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
            }
            catch (Exception e)
            {
                Console.WriteLine(e.ToString());
            }
        }
    }
}
