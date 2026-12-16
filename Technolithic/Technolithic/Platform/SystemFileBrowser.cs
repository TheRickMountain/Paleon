using System;
using System.Diagnostics;
using System.IO;

namespace Technolithic
{
    public class SystemFileBrowser : IFileBrowser
    {
        public bool IsAvailable => OperatingSystem.IsWindows() || OperatingSystem.IsLinux();

        public void OpenFolder(string path)
        {
            if (IsAvailable == false || Directory.Exists(path) == false) return;

            try
            {
                ProcessStartInfo startInfo = new ProcessStartInfo(OperatingSystem.IsWindows() ? "explorer.exe" : "xdg-open");
                startInfo.ArgumentList.Add(path);
                Process.Start(startInfo);
            }
            catch (Exception e)
            {
                Console.WriteLine(e.ToString());
            }
        }
    }
}
