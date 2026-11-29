using System.Collections.Generic;

namespace Technolithic
{
    public sealed class Reservations
    {
        public Dictionary<Item, int> Counts { get; } = new Dictionary<Item, int>();
        public int TotalCount { get; set; }
    }
}
