using System;
using System.Collections.Generic;
using System.Linq;

namespace Technolithic
{
    // A labor that sends a creature to carry items: it plans a trip and turns it into a CarryTask
    public abstract class CarryLabor : Labor
    {
        protected CarryLabor(LaborType laborType) : base(laborType)
        {

        }

        public override void CreateTasks(CreatureCmp creature)
        {
            throw new NotImplementedException();
        }

        protected DeliveryPlan Plan(CreatureCmp creature, IEnumerable<DeliverySpot> sources, IEnumerable<DeliverySpot> targets)
        {
            return DeliveryPlanner.Plan(creature.Movement.CurrentTile.ToPoint(), sources, targets, creature.CarryCapacity,
                Engine.Instance.LogisticsData.BatchRadius, inventory => inventory.GetReachableTile(creature) != null);
        }

        protected static DeliverySpot Spot(Inventory inventory, int count, int priority = 0)
        {
            return new DeliverySpot(inventory, inventory.GetLocation().ToPoint(), count, priority);
        }

        protected bool StartTrip(CreatureCmp creature, Item item, DeliveryPlan plan)
        {
            if (PrepareHaulingTool(creature) == false)
                return false;

            ItemTransfer[] transfers = plan.Drops
                .Select(drop => new ItemTransfer(plan.Source, drop.Target, item, drop.Count))
                .ToArray();

            AddTask(creature, new CarryTask(creature, transfers));

            return true;
        }

        // Animals carry only with a hauling tool; settlers take one when there is any
        private bool PrepareHaulingTool(CreatureCmp creature)
        {
            if (creature.CreatureEquipment.HasTool(ToolType.Hauling))
                return true;

            var tool = GameplayScene.WorldManager.FindTool(creature, ToolType.Hauling);

            if (tool?.Item1 != null)
            {
                AddTask(creature, new EquipItemTask(creature, tool.Item1, tool.Item2));
                return true;
            }

            return creature.CreatureType != CreatureType.Animal;
        }
    }
}
