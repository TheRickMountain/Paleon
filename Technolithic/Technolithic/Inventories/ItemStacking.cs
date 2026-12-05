using System;
using System.Collections.Generic;

namespace Technolithic
{
    public readonly record struct ItemStack(int Count, float Durability);

    // The same rules as Inventory.AddCargo: items without durability form one stack, items with durability
    // stack within 20%, equipment stacks only with equal durability.
    // Stacks are kept in take order: food goes from the stalest, equipment from the most intact
    public static class ItemStacking
    {
        public const float AllowedDurabilityDifference = 0.2f;

        private static readonly Comparison<ItemStack> stalestFirst = (x, y) => x.Durability.CompareTo(y.Durability);
        private static readonly Comparison<ItemStack> mostIntactFirst = (x, y) => y.Durability.CompareTo(x.Durability);

        public static bool CanMerge(Item item, float durability1, float durability2)
        {
            if (item.IsStackable == false)
                return durability1 == durability2;

            if (item.Durability <= 0)
                return true;

            float difference = Math.Abs(durability1 - durability2) / item.Durability;

            return difference <= AllowedDurabilityDifference;
        }

        public static void Add(Item item, List<ItemStack> stacks, int count, float durability)
        {
            for (int i = 0; i < stacks.Count; i++)
            {
                ItemStack stack = stacks[i];

                if (CanMerge(item, stack.Durability, durability) == false)
                    continue;

                int total = stack.Count + count;
                float averageDurability = (stack.Count * stack.Durability + count * durability) / total;
                stacks[i] = new ItemStack(total, averageDurability);
                SortInTakeOrder(item, stacks);
                return;
            }

            stacks.Add(new ItemStack(count, durability));
            SortInTakeOrder(item, stacks);
        }

        public static void RemoveInTakeOrder(List<ItemStack> stacks, int count)
        {
            while (count > 0)
            {
                ItemStack first = stacks[0];
                int part = Math.Min(first.Count, count);

                if (part == first.Count)
                    stacks.RemoveAt(0);
                else
                    stacks[0] = first with { Count = first.Count - part };

                count -= part;
            }
        }

        public static void MoveInTakeOrder(Item item, List<ItemStack> from, List<ItemStack> to, int count)
        {
            while (count > 0)
            {
                ItemStack first = from[0];
                int part = Math.Min(first.Count, count);

                RemoveInTakeOrder(from, part);
                Add(item, to, part, first.Durability);

                count -= part;
            }
        }

        private static void SortInTakeOrder(Item item, List<ItemStack> stacks)
        {
            stacks.Sort(item.IsStackable ? stalestFirst : mostIntactFirst);
        }
    }
}
