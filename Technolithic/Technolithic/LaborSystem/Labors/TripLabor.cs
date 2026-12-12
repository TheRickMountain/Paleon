using Microsoft.Xna.Framework;
using System;

namespace Technolithic
{
    // A labor that plans one trip with TripPlanner and carries it out with a TripTask
    public abstract class TripLabor : Labor
    {
        // The same for every carrier until creatures get their own carry capacity in data
        public const int CarryCapacity = 4;

        private readonly TripPlan plan = new TripPlan();

        protected TripLabor(LaborType laborType) : base(laborType)
        {
            Repeat = true;
            IsMultiCreatureLabor = true;
        }

        protected abstract bool Plan(TripPlanner planner, int zone, Point carrier, TripPlan plan);

        public override bool Check(CreatureCmp creature)
        {
            Tile tile = creature.Movement.CurrentTile;

            if (tile.Room == null)
                return false;

            // An animal can't carry without a tool: finding one is much cheaper than planning the trip.
            if (creature.CreatureType == CreatureType.Animal && creature.CreatureEquipment.HasTool(ToolType.Hauling) == false
                && GameplayScene.WorldManager.FindTool(creature, ToolType.Hauling)?.Item1 == null)
                return false;

            World world = GameplayScene.Instance.World;

            if (Plan(world.TripPlanner, tile.Room.Id, new Point(tile.X, tile.Y), plan) == false)
                return false;

            if (creature.CreatureEquipment.HasTool(ToolType.Hauling) == false)
            {
                var tool = GameplayScene.WorldManager.FindTool(creature, ToolType.Hauling);

                if (tool?.Item1 != null)
                    AddTask(creature, new EquipItemTask(creature, tool.Item1, tool.Item2));
                else if (creature.CreatureType == CreatureType.Animal)
                    return false;
            }

            AddTask(creature, new TripTask(creature, world.Inventories, plan));

            return true;
        }

        public override void CreateTasks(CreatureCmp creature)
        {
            throw new NotImplementedException();
        }
    }
}
