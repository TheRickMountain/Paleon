using Microsoft.Xna.Framework;
using Steamworks;
using System;

namespace Technolithic
{
    // Steam for the game: connects at startup, runs Steam events every frame and disconnects on exit
    public class SteamPlatform : GameComponent
    {
        private const uint APP_ID = 1554220;

        // Startup option for debug tools; it must be set before Start
        public static bool IsEnabled { get; set; } = true;

        private SteamPlatform(Game game) : base(game)
        {
        }

        // Without Steam the game keeps the default platform services
        public static void Start(Game game)
        {
            if (IsEnabled == false)
                return;

            try
            {
                // Steam events are run in Update, so they reach the game on the main thread
                SteamClient.Init(APP_ID, asyncCallbacks: false);
            }
            catch (Exception e)
            {
                Console.WriteLine(e.ToString());
                return;
            }

            ConfigureServices();

            game.Components.Add(new SteamPlatform(game));
            game.Exiting += (sender, args) => SteamClient.Shutdown();
        }

        public override void Update(GameTime gameTime)
        {
            SteamClient.RunCallbacks();
        }

        private static void ConfigureServices()
        {
            PlatformServices.OnScreenKeyboard = new SteamOnScreenKeyboard();
            PlatformServices.Achievements = new SteamAchievementService();

            // Steam Deck game mode has no desktop: no file manager, and a browser window would open behind the game
            if (SteamUtils.IsRunningOnSteamDeck)
            {
                PlatformServices.FileBrowser = new NoFileBrowser();
                PlatformServices.WebBrowser = new SteamOverlayWebBrowser();
            }
        }
    }
}
