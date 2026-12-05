using Microsoft.Xna.Framework;

namespace Technolithic
{
    public class HaulLabor : TripLabor
    {
        public HaulLabor() : base(LaborType.Haul)
        {
        }

        protected override bool Plan(TripPlanner planner, int zone, Point carrier, TripPlan plan)
        {
            return planner.PlanHaul(zone, carrier, CarryCapacity, plan);
        }
    }
}
