using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;

namespace Technolithic
{
    public interface ISupplyTarget : IApproachable
    {
        Inventory Inventory { get; }

        void GetLocation(List<int> zones, out Point position);

        Action<ISupplyTarget> OnRemovedCallback { get; set; }
    }
}
