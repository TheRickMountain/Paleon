using System;
using System.Collections.Generic;

namespace Technolithic
{
    public readonly record struct ItemStack(int Count, float Durability);

    // The same rules as Inventory.AddCargo: items without durability form one stack, items with durability
    // stack within 20%, equipment stacks only with equal durability. Stacks are kept from the stalest to the freshest
    public static class ItemStacking
    {
        public const float AllowedDurabilityDifference = 0.2f;

        private static readonly Comparison<ItemStack> fromStalest = (x, y) => x.Durability.CompareTo(y.Durability);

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
                stacks.Sort(fromStalest);
                return;
            }

            stacks.Add(new ItemStack(count, durability));
            stacks.Sort(fromStalest);
        }

        public static void RemoveFromStalest(List<ItemStack> stacks, int count)
        {
            while (count > 0)
            {
                ItemStack stalest = stacks[0];
                int part = Math.Min(stalest.Count, count);

                if (part == stalest.Count)
                    stacks.RemoveAt(0);
                else
                    stacks[0] = stalest with { Count = stalest.Count - part };

                count -= part;
            }
        }

        public static void MoveFromStalest(Item item, List<ItemStack> from, List<ItemStack> to, int count)
        {
            while (count > 0)
            {
                ItemStack stalest = from[0];
                int part = Math.Min(stalest.Count, count);

                RemoveFromStalest(from, part);
                Add(item, to, part, stalest.Durability);

                count -= part;
            }
        }
    }
}
