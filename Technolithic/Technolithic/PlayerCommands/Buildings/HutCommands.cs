namespace Technolithic
{
    public sealed record AssignToHutCommand(int HutId, int CreatureId, int Slot) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(HutId, out HutBuildingCmp hut) == false
                || GameplayScene.Entities.TryGet(CreatureId, out CreatureCmp creature) == false)
            {
                return false;
            }

            hut.AssignCreature(creature, Slot);
            return true;
        }
    }

    public sealed record EvictFromHutCommand(int HutId, int CreatureId) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(HutId, out HutBuildingCmp hut) == false
                || GameplayScene.Entities.TryGet(CreatureId, out CreatureCmp creature) == false)
            {
                return false;
            }

            creature.WakeUp();

            hut.UnassignCreature(creature);
            return true;
        }
    }
}
