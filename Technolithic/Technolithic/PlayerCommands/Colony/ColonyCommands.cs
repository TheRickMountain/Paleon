using System.Collections.Generic;

namespace Technolithic
{
    // Rations, the ration for new settlers and resource limits: settings of the whole colony.

    public sealed record SetFoodAllowedCommand(IReadOnlyList<int> SettlerIds, Item Food, bool Allowed) : IPlayerCommand
    {
        public bool Execute()
        {
            foreach (int settlerId in SettlerIds)
            {
                if (GameplayScene.Entities.TryGet(settlerId, out SettlerCmp settler))
                {
                    settler.FoodRation.SetFilter(Food, Allowed);
                }
            }

            return true;
        }
    }

    public sealed record SetNewSettlerFoodCommand(Item Food, bool Allowed) : IPlayerCommand
    {
        public bool Execute()
        {
            GameplayScene.WorldManager.NewSettlerFoodRationFilters[Food] = Allowed;
            return true;
        }
    }

    public sealed record SetResourceLimitsCommand(IReadOnlyDictionary<Item, int> Limits) : IPlayerCommand
    {
        public bool Execute()
        {
            foreach (var kvp in Limits)
            {
                GameplayScene.Instance.ResourcesLimitManager.SetItemLimit(kvp.Key, kvp.Value);
            }

            return true;
        }
    }
}
