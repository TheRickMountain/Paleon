using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Technolithic
{
    // A place to take items from or bring them to: where it is, how many items it gives or takes, how much it is preferred
    public sealed record DeliverySpot(Inventory Inventory, Point Position, int Count, int Priority = 0);

    public sealed record DeliveryDrop(Inventory Target, int Count);

    public sealed record DeliveryPlan(Inventory Source, IReadOnlyList<DeliveryDrop> Drops);

    // Plans one trip with items of one kind: the source nearest to the carrier, then the best target for that source
    public static class DeliveryPlanner
    {
        public static DeliveryPlan Plan(Point carrier, IEnumerable<DeliverySpot> sources, IEnumerable<DeliverySpot> targets,
            int carryCapacity, Func<Inventory, bool> isReachable)
        {
            DeliverySpot source = FindBest(sources, carrier, isReachable);
            if (source == null)
                return null;

            DeliverySpot target = FindBest(targets, source.Position, isReachable);
            if (target == null)
                return null;

            int count = Math.Min(carryCapacity, Math.Min(source.Count, target.Count));

            return new DeliveryPlan(source.Inventory, [new DeliveryDrop(target.Inventory, count)]);
        }

        // Higher priority first, then the nearest. Reachability is checked only until a reachable spot is found.
        private static DeliverySpot FindBest(IEnumerable<DeliverySpot> spots, Point from, Func<Inventory, bool> isReachable)
        {
            return spots
                .Where(spot => spot.Count > 0)
                .OrderByDescending(spot => spot.Priority)
                .ThenBy(spot => MathUtils.DistanceSquared(spot.Position, from))
                .FirstOrDefault(spot => isReachable(spot.Inventory));
        }
    }
}
