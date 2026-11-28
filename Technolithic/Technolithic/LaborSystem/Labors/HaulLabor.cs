using System.Collections.Generic;
using System.Linq;

namespace Technolithic
{
    // Takes items lying in the creature's room to storages, preferring storages with a higher priority
    public class HaulLabor : CarryLabor
    {
        public HaulLabor() : base(LaborType.Haul)
        {

        }

        public override bool Check(CreatureCmp creature)
        {
            WorldManager world = GameplayScene.WorldManager;
            int roomId = creature.Movement.CurrentTile.Room.Id;
            Dictionary<Item, List<Inventory>> storagesWithSpace = world.StorageManager.StorageThatHaveEmptySpaceForItems[roomId];

            foreach (var (item, piles) in world.TilesThatHaveItems[roomId])
            {
                if (storagesWithSpace.TryGetValue(item, out List<Inventory> storages) == false)
                    continue;

                DeliveryPlan plan = Plan(creature,
                    piles.Select(pile => Spot(pile, pile.GetAvailableItemCount(item))),
                    storages.Select(storage => Spot(storage, storage.GetFreeSpace(item), GetPriority(storage))));

                if (plan != null)
                    return StartTrip(creature, item, plan);
            }

            return false;
        }

        private static int GetPriority(Inventory storage)
        {
            return (storage.BuildingCmp as StorageBuildingCmp).Priority;
        }
    }
}
