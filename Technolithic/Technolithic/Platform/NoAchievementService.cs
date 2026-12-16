using System.Collections.Generic;

namespace Technolithic
{
    public class NoAchievementService : IAchievementService
    {
        public void Unlock(AchievementId id)
        {
        }

        public void Sync(IEnumerable<AchievementId> unlockedIds)
        {
        }
    }
}
