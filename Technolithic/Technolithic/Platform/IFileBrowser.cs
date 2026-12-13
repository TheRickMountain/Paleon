namespace Technolithic
{
    // Shows a folder of the player's computer in the system file manager
    public interface IFileBrowser
    {
        bool IsAvailable { get; }

        void OpenFolder(string path);
    }
}
