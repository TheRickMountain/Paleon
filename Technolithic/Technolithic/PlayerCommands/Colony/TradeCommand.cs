using System.Collections.Generic;

namespace Technolithic
{
    // Sells goods from the storages and gets the bought ones at the trading post; the trader keeps the rest.
    public sealed record TradeCommand(int PostId, IReadOnlyDictionary<ITradable, int> ToBuy,
        IReadOnlyDictionary<ITradable, int> ToSell) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(PostId, out TradingPostBuildingCmp post) == false)
                return false;

            foreach (var kvp in ToSell)
            {
                ITradable tradable = kvp.Key;

                if (tradable is Item)
                {
                    Item item = (Item)tradable;

                    int weightToSell = kvp.Value;

                    foreach (var storage in GameplayScene.WorldManager.StorageManager.Storages)
                    {
                        int availableWeight = storage.Inventory.GetAvailableItemCount(item);
                        if (availableWeight <= 0)
                            continue;

                        if (weightToSell <= availableWeight)
                        {
                            storage.Inventory.PopItem(item, weightToSell);
                            break;
                        }
                        else
                        {
                            storage.Inventory.PopItem(item, availableWeight);
                            weightToSell -= availableWeight;
                        }
                    }
                }
            }

            Tile traderCurrentTile = post.GetReachableTile();

            foreach (var kvp in ToBuy)
            {
                ITradable tradable = kvp.Key;
                int tradableAmount = kvp.Value;

                if (tradable is Item)
                {
                    Item item = (Item) tradable;

                    GameplayScene.Instance.World.TileItems.Drop(traderCurrentTile, item, tradableAmount);
                }
                else if(tradable is AnimalTemplate)
                {
                    for (int i = 0; i < tradableAmount; i++)
                    {
                        AnimalTemplate animalTemplate = (AnimalTemplate)tradable;

                        GameplayScene.Instance.SpawnAnimal(traderCurrentTile.X, traderCurrentTile.Y, animalTemplate, animalTemplate.DaysUntilAging);
                    }
                }
            }

            post.SetAssortment(GetRemainingGoods(post));

            return true;
        }

        private Dictionary<ITradable, int> GetRemainingGoods(TradingPostBuildingCmp post)
        {
            Dictionary<ITradable, int> remaining = new Dictionary<ITradable, int>();

            foreach (var (good, quantity) in post.GetGoods())
            {
                remaining.Add(good, quantity - (ToBuy.TryGetValue(good, out int bought) ? bought : 0));
            }

            return remaining;
        }
    }
}
