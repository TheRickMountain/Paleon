using System.Collections.Generic;

namespace Technolithic
{
    public class ItemsDecayer
    {

        public List<Inventory> Inventories { get; private set; }

        // Spoiling can empty a pile, and an empty pile leaves Inventories while they are walked
        private readonly List<Inventory> inventoriesToDecay = new List<Inventory>();
        private readonly List<ItemStack> spoiled = new List<ItemStack>();

        private float timer;

        public ItemsDecayer()
        {
            Inventories = new List<Inventory>();
        }

        public void Update(Season currentSeason)
        {
            timer += Engine.GameDeltaTime;

            if (timer < 1.0f) return;

            timer = 0.0f;

            inventoriesToDecay.Clear();
            inventoriesToDecay.AddRange(Inventories);

            foreach (var inventory in inventoriesToDecay)
            {
                for (int i = 0; i < ItemDatabase.Decayable.Count; i++)
                {
                    Item item = ItemDatabase.Decayable[i];
                    float spoilagePerMinute = item.SpoilageRate / (float)(WorldState.MINUTES_PER_HOUR * WorldState.HOURS_PER_CYCLE);

                    if (currentSeason == Season.Winter)
                    {
                        spoilagePerMinute /= 3f;
                    }
                    else
                    {
                        if (inventory.BuildingCmp != null && inventory.BuildingCmp.BuildingTemplate.BuildingType == BuildingType.Stockpile)
                        {
                            spoilagePerMinute /= inventory.BuildingCmp.BuildingTemplate.Storage.ShelfLifeOfProducts;
                        }
                    }

                    spoiled.Clear();
                    inventory.Decay(item, spoilagePerMinute, spoiled);

                    foreach (ItemStack _ in spoiled)
                    {
                        GameplayScene.UIRootNodeScript.NotificationsUI.GetComponent<NotificationsUIScript>()
                            .AddNotification($"{item.Name} {Localization.GetLocalizedText("spoiled").ToLower()}", NotificationLevel.WARNING);
                    }
                }
            }
        }
    }
}
