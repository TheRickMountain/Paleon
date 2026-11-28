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

    // Plans one trip with items of one kind: the source nearest to the carrier, the best target for that source,
    // then more targets near the first one while the carrier has items left
    public static class DeliveryPlanner
    {
        public static DeliveryPlan Plan(Point carrier, IEnumerable<DeliverySpot> sources, IEnumerable<DeliverySpot> targets,
            int carryCapacity, int batchRadius, Func<Inventory, bool> isReachable)
        {
            DeliverySpot source = FindBest(sources, carrier, isReachable);
            if (source == null)
                return null;

            List<DeliverySpot> candidates = targets.ToList();

            DeliverySpot first = FindBest(candidates, source.Position, isReachable);
            if (first == null)
                return null;

            // The other targets lie near the first one, so the trip doesn't wander across the map
            candidates.RemoveAll(spot => MathUtils.DistanceSquared(spot.Position, first.Position) > batchRadius * batchRadius);

            List<DeliveryDrop> drops = new List<DeliveryDrop>();
            int itemsLeft = Math.Min(carryCapacity, source.Count);

            for (DeliverySpot target = first; target != null && itemsLeft > 0; target = FindBest(candidates, target.Position, isReachable))
            {
                int count = Math.Min(itemsLeft, target.Count);

                drops.Add(new DeliveryDrop(target.Inventory, count));
                itemsLeft -= count;
                candidates.Remove(target);
            }

            return new DeliveryPlan(source.Inventory, drops);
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
