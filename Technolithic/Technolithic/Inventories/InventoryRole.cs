using System;

namespace Technolithic
{
    // Declared in flow order: items move from givers to storages to buildings
    public enum InventoryRole
    {
        Giver,
        Storage,
        Building,
        Hands
    }

    public readonly struct InventoryPriority : IComparable<InventoryPriority>
    {
        // As the number keys: 1 is the least urgent, 9 the most
        public const int MinLevel = 1;
        public const int MaxLevel = 9;
        public const int DefaultLevel = 5;

        public InventoryRole Role { get; }
        public int Level { get; }

        public InventoryPriority(InventoryRole role, int level)
        {
            if (role == InventoryRole.Hands)
                throw new ArgumentException("Hands don't take part in the item flow", nameof(role));

            CheckLevel(level);

            Role = role;
            Level = level;
        }

        public int CompareTo(InventoryPriority other)
        {
            int byGroup = ((int)Role).CompareTo((int)other.Role);

            return byGroup != 0 ? byGroup : Level.CompareTo(other.Level);
        }

        public bool IsHigherThan(InventoryPriority other)
        {
            return CompareTo(other) > 0;
        }

        // Older saves kept the storage priority from -4 to 4, with 0 as the default
        public static int FromOldStoragePriority(int priority)
        {
            return Math.Clamp(priority + DefaultLevel, MinLevel, MaxLevel);
        }

        public static void CheckLevel(int level)
        {
            if (level < MinLevel || level > MaxLevel)
                throw new ArgumentOutOfRangeException(nameof(level), level, $"Level must be from {MinLevel} to {MaxLevel}");
        }
    }
}
