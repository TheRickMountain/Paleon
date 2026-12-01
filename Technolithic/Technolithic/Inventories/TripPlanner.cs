using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;

namespace Technolithic
{
    // Plans one carrier trip by the agreed flow rules. It only reads the store: reserving the planned
    // transfers is up to the caller. Buffers are reused, so planning doesn't allocate
    public class TripPlanner
    {
        public const float DefaultExtraStopRadius = 6;

        public static readonly Func<Point, Point, float> StraightLine =
            (a, b) => Vector2.Distance(a.ToVector2(), b.ToVector2());

        private struct Stop
        {
            public InventoryId Inventory;
            public int Count;
        }

        private struct Option
        {
            public InventoryId Source;
            public InventoryId Target;
            public Item Item;
            public int Level;
            public float Cost;
        }

        private static readonly Comparison<Option> byLevelThenCost = (x, y) =>
        {
            int result = y.Level.CompareTo(x.Level);
            if (result == 0) result = x.Cost.CompareTo(y.Cost);
            return result != 0 ? result : CompareIds(x, y);
        };

        private static readonly Comparison<Option> byCostThenLowerLevel = (x, y) =>
        {
            int result = x.Cost.CompareTo(y.Cost);
            if (result == 0) result = x.Level.CompareTo(y.Level);
            return result != 0 ? result : CompareIds(x, y);
        };

        private readonly InventoryStore store;
        private readonly Func<Point, Point, float> distance;
        private readonly float extraStopRadius;

        private readonly List<Item> items = new List<Item>();
        private readonly List<Item> givenItems = new List<Item>();
        private readonly List<InventoryId> found = new List<InventoryId>();
        private readonly List<InventoryId> storages = new List<InventoryId>();
        private readonly List<InventoryId> nearby = new List<InventoryId>();
        private readonly List<Option> options = new List<Option>();
        private readonly List<Stop> pickups = new List<Stop>();
        private readonly List<Stop> drops = new List<Stop>();

        public TripPlanner(InventoryStore store, Func<Point, Point, float> distance = null,
            float extraStopRadius = DefaultExtraStopRadius)
        {
            this.store = store;
            this.distance = distance ?? StraightLine;
            this.extraStopRadius = extraStopRadius;
        }

        // Target: the building with the highest level, then the nearest to the carrier.
        // Source: the one giving the shortest trip carrier → source → building, a lower priority on a tie
        public bool PlanSupply(int zone, Point carrier, int capacity, TripPlan plan)
        {
            CheckCapacity(capacity);
            plan.Clear();
            options.Clear();

            store.FindWantedItems(zone, items);
            store.FindGivenItems(zone, givenItems);

            if (items.Count == 0 || givenItems.Count == 0)
                return false;

            foreach (Item item in items)
            {
                // Givers are piles, producers and storages: always below any building
                if (givenItems.Contains(item) == false)
                    continue;

                store.FindReceivers(zone, item, found);

                foreach (InventoryId target in found)
                {
                    options.Add(new Option
                    {
                        Target = target,
                        Item = item,
                        Level = store.GetPriority(target).Level,
                        Cost = distance(carrier, store.GetPosition(target))
                    });
                }
            }

            options.Sort(byLevelThenCost);

            foreach (Option option in options)
            {
                InventoryId source = ChooseSupplySource(zone, carrier, option.Item, option.Target);

                if (source.IsNone)
                    continue;

                int wanted = CollectSupplyDrops(zone, option.Item, option.Target, capacity);
                CollectPickups(zone, option.Item, source, LowestDropPriority(), onlyPiles: false, wanted);
                Fill(plan, TripKind.Supply, option.Item, wanted);
                return true;
            }

            return false;
        }

        // Piles first: the highest pile level, then the shortest trip carrier → pile → storage.
        // Without piles: from a lower storage to a higher one, the shortest trip, a lower storage on a tie
        public bool PlanHaul(int zone, Point carrier, int capacity, TripPlan plan)
        {
            CheckCapacity(capacity);
            plan.Clear();

            store.FindStorages(zone, storages);

            if (storages.Count == 0)
                return false;

            store.FindGivenItems(zone, items);

            return PlanHaulFrom(InventoryRole.Giver, byLevelThenCost, zone, carrier, capacity, plan)
                || PlanHaulFrom(InventoryRole.Storage, byCostThenLowerLevel, zone, carrier, capacity, plan);
        }

        private bool PlanHaulFrom(InventoryRole sourceRole, Comparison<Option> order, int zone, Point carrier,
            int capacity, TripPlan plan)
        {
            options.Clear();

            foreach (Item item in items)
            {
                store.FindGivers(zone, item, found);

                foreach (InventoryId source in found)
                {
                    if (store.GetRole(source) != sourceRole)
                        continue;

                    InventoryId target = ChooseStorage(item, source);

                    if (target.IsNone)
                        continue;

                    options.Add(new Option
                    {
                        Source = source,
                        Target = target,
                        Item = item,
                        Level = store.GetPriority(source).Level,
                        Cost = TripCost(carrier, source, target)
                    });
                }
            }

            if (options.Count == 0)
                return false;

            options.Sort(order);
            Option best = options[0];

            int wanted = Math.Min(capacity, store.FreeSpace(best.Target, best.Item));
            drops.Clear();
            drops.Add(new Stop { Inventory = best.Target, Count = wanted });

            if (sourceRole == InventoryRole.Giver)
            {
                CollectPickups(zone, best.Item, best.Source, store.GetPriority(best.Target), onlyPiles: true, wanted);
            }
            else
            {
                pickups.Clear();
                pickups.Add(new Stop { Inventory = best.Source, Count = store.Available(best.Source, best.Item) });
            }

            Fill(plan, TripKind.Haul, best.Item, wanted);
            return true;
        }

        private InventoryId ChooseSupplySource(int zone, Point carrier, Item item, InventoryId target)
        {
            InventoryPriority targetPriority = store.GetPriority(target);
            InventoryId best = InventoryId.None;
            float bestCost = 0;
            InventoryPriority bestPriority = default;

            store.FindGivers(zone, item, found);

            foreach (InventoryId source in found)
            {
                InventoryPriority priority = store.GetPriority(source);

                if (targetPriority.IsHigherThan(priority) == false)
                    continue;

                float cost = TripCost(carrier, source, target);

                bool isBetter = best.IsNone
                    || cost < bestCost
                    || (cost == bestCost && priority.CompareTo(bestPriority) < 0)
                    || (cost == bestCost && priority.CompareTo(bestPriority) == 0 && source.Index < best.Index);

                if (isBetter)
                {
                    best = source;
                    bestCost = cost;
                    bestPriority = priority;
                }
            }

            return best;
        }

        // The storage with the highest level, then the nearest to the source
        private InventoryId ChooseStorage(Item item, InventoryId source)
        {
            InventoryPriority sourcePriority = store.GetPriority(source);
            Point sourcePosition = store.GetPosition(source);
            InventoryId best = InventoryId.None;
            int bestLevel = 0;
            float bestDistance = 0;

            foreach (InventoryId storage in storages)
            {
                if (storage == source || store.FreeSpace(storage, item) <= 0)
                    continue;

                InventoryPriority priority = store.GetPriority(storage);

                if (priority.IsHigherThan(sourcePriority) == false)
                    continue;

                float storageDistance = distance(sourcePosition, store.GetPosition(storage));

                bool isBetter = best.IsNone
                    || priority.Level > bestLevel
                    || (priority.Level == bestLevel && storageDistance < bestDistance)
                    || (priority.Level == bestLevel && storageDistance == bestDistance && storage.Index < best.Index);

                if (isBetter)
                {
                    best = storage;
                    bestLevel = priority.Level;
                    bestDistance = storageDistance;
                }
            }

            return best;
        }

        // The first building plus buildings near it wanting the same item; returns how much the trip will carry
        private int CollectSupplyDrops(int zone, Item item, InventoryId first, int capacity)
        {
            drops.Clear();
            drops.Add(new Stop { Inventory = first, Count = store.FreeSpace(first, item) });

            store.FindReceivers(zone, item, found);
            nearby.Clear();

            foreach (InventoryId target in found)
            {
                if (target != first && IsNear(first, target))
                    nearby.Add(target);
            }

            return Math.Min(capacity, AddNearbyStops(drops, item, areSources: false, capacity));
        }

        // The first source plus sources near it, all below every drop
        private void CollectPickups(int zone, Item item, InventoryId first, InventoryPriority below, bool onlyPiles,
            int wanted)
        {
            pickups.Clear();
            pickups.Add(new Stop { Inventory = first, Count = store.Available(first, item) });

            store.FindGivers(zone, item, found);
            nearby.Clear();

            foreach (InventoryId source in found)
            {
                if (source == first || IsNear(first, source) == false)
                    continue;

                if (onlyPiles && store.GetRole(source) != InventoryRole.Giver)
                    continue;

                if (below.IsHigherThan(store.GetPriority(source)))
                    nearby.Add(source);
            }

            AddNearbyStops(pickups, item, areSources: true, wanted);
        }

        // Each next stop is the nearest to the previous one, until the needed amount is reached
        private int AddNearbyStops(List<Stop> stops, Item item, bool areSources, int needed)
        {
            int total = stops[0].Count;
            Point last = store.GetPosition(stops[0].Inventory);

            while (total < needed && nearby.Count > 0)
            {
                int nearest = IndexOfNearest(last);
                InventoryId next = nearby[nearest];
                nearby[nearest] = nearby[nearby.Count - 1];
                nearby.RemoveAt(nearby.Count - 1);

                int count = areSources ? store.Available(next, item) : store.FreeSpace(next, item);
                stops.Add(new Stop { Inventory = next, Count = count });
                total += count;
                last = store.GetPosition(next);
            }

            return total;
        }

        private void Fill(TripPlan plan, TripKind kind, Item item, int wanted)
        {
            plan.Kind = kind;
            plan.Item = item;

            int left = wanted;
            int pickupIndex = 0;
            int dropIndex = 0;
            int pickupLeft = pickups[0].Count;
            int dropLeft = drops[0].Count;

            while (left > 0 && pickupIndex < pickups.Count && dropIndex < drops.Count)
            {
                int count = Math.Min(left, Math.Min(pickupLeft, dropLeft));

                if (count > 0)
                {
                    InventoryId from = pickups[pickupIndex].Inventory;
                    InventoryId to = drops[dropIndex].Inventory;

                    plan.Transfers.Add(new PlannedTransfer(from, to, count));
                    AddStop(plan.Pickups, from);
                    AddStop(plan.Drops, to);

                    left -= count;
                    pickupLeft -= count;
                    dropLeft -= count;
                }

                if (pickupLeft == 0 && ++pickupIndex < pickups.Count)
                    pickupLeft = pickups[pickupIndex].Count;

                if (dropLeft == 0 && ++dropIndex < drops.Count)
                    dropLeft = drops[dropIndex].Count;
            }
        }

        private InventoryPriority LowestDropPriority()
        {
            InventoryPriority lowest = store.GetPriority(drops[0].Inventory);

            for (int i = 1; i < drops.Count; i++)
            {
                InventoryPriority priority = store.GetPriority(drops[i].Inventory);

                if (priority.CompareTo(lowest) < 0)
                    lowest = priority;
            }

            return lowest;
        }

        private int IndexOfNearest(Point from)
        {
            int nearest = 0;
            float nearestDistance = distance(from, store.GetPosition(nearby[0]));

            for (int i = 1; i < nearby.Count; i++)
            {
                float candidateDistance = distance(from, store.GetPosition(nearby[i]));

                if (candidateDistance < nearestDistance
                    || (candidateDistance == nearestDistance && nearby[i].Index < nearby[nearest].Index))
                {
                    nearest = i;
                    nearestDistance = candidateDistance;
                }
            }

            return nearest;
        }

        private bool IsNear(InventoryId center, InventoryId other)
        {
            return distance(store.GetPosition(center), store.GetPosition(other)) <= extraStopRadius;
        }

        private float TripCost(Point carrier, InventoryId source, InventoryId target)
        {
            Point sourcePosition = store.GetPosition(source);

            return distance(carrier, sourcePosition) + distance(sourcePosition, store.GetPosition(target));
        }

        private static void AddStop(List<InventoryId> stops, InventoryId id)
        {
            if (stops.Count == 0 || stops[stops.Count - 1] != id)
                stops.Add(id);
        }

        private static int CompareIds(Option x, Option y)
        {
            int result = x.Source.Index.CompareTo(y.Source.Index);

            return result != 0 ? result : x.Target.Index.CompareTo(y.Target.Index);
        }

        private static void CheckCapacity(int capacity)
        {
            if (capacity <= 0)
                throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "Capacity must be positive");
        }
    }
}
