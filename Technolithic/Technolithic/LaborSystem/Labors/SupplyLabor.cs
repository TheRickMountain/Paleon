using System.Collections.Generic;
using System.Linq;

namespace Technolithic
{
    // Brings items that construction sites and buildings require, from storages or from piles in the creature's room
    public class SupplyLabor : CarryLabor
    {
        public SupplyLabor() : base(LaborType.Supply)
        {

        }

        public override bool Check(CreatureCmp creature)
        {
            WorldManager world = GameplayScene.WorldManager;
            Dictionary<Item, List<Inventory>> roomPiles = world.TilesThatHaveItems[creature.Movement.CurrentTile.Room.Id];

            foreach (var (item, targets) in world.BuildingsThatRequireItemsV2)
            {
                IEnumerable<Inventory> sources = world.StoragesThatHaveItemsV2.GetValueOrDefault(item, [])
                    .Concat(roomPiles.GetValueOrDefault(item, []));

                DeliveryPlan plan = Plan(creature,
                    sources.Select(source => Spot(source, source.GetAvailableItemCount(item))),
                    targets.Select(target => Spot(target, target.GetFreeSpace(item))));

                if (plan != null)
                    return StartTrip(creature, item, plan);
            }

            return false;
        }
    }
}
