using System.Collections.Generic;

namespace Technolithic
{
    // Achievements of the player's account on the platform; the game save keeps its own list
    public interface IAchievementService
    {
        void Unlock(AchievementId id);

        // Unlocks on the platform what the save has unlocked, e.g. in a save made without the platform
        void Sync(IEnumerable<AchievementId> unlockedIds);
    }
}
