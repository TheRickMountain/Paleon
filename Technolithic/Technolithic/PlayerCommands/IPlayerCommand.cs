namespace Technolithic
{
    // A change to the world the player asked for. Commands are queued during the frame and executed together
    // before the simulation update, so they must not read input.
    public interface IPlayerCommand
    {
        // False when nothing could be done, e.g. a building that doesn't fit.
        bool Execute();
    }
}
