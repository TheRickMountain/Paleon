namespace Technolithic
{
    // For platforms without a file manager the player can see, like Steam Deck game mode
    public class NoFileBrowser : IFileBrowser
    {
        public bool IsAvailable => false;

        public void OpenFolder(string path)
        {
        }
    }
}
