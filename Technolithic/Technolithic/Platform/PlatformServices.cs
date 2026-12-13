namespace Technolithic
{
    // What differs between platforms; chosen once at startup, before the main menu is created
    public static class PlatformServices
    {
        public static IFileBrowser FileBrowser { get; set; } = new SystemFileBrowser();

        public static IWebBrowser WebBrowser { get; set; } = new SystemWebBrowser();

        public static IOnScreenKeyboard OnScreenKeyboard { get; set; } = new NoOnScreenKeyboard();
    }
}
