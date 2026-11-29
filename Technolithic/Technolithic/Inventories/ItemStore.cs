using System.Collections.Generic;

namespace Technolithic
{
    public sealed class ItemStore
    {
        public Dictionary<Item, List<ItemContainer>> Containers { get; } = new Dictionary<Item, List<ItemContainer>>();
        public Dictionary<Item, int> Counts { get; } = new Dictionary<Item, int>();
        public int TotalCount { get; set; }
    }
}
