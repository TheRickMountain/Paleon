using Microsoft.Xna.Framework;

namespace Technolithic
{
    public class SupplyLabor : TripLabor
    {
        public SupplyLabor() : base(LaborType.Supply)
        {
        }

        protected override bool Plan(TripPlanner planner, int zone, Point carrier, TripPlan plan)
        {
            return planner.PlanSupply(zone, carrier, CarryCapacity, plan);
        }
    }
}
