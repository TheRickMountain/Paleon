namespace Technolithic
{
    public sealed record AssignToHutCommand(HutBuildingCmp Hut, CreatureCmp Creature, int Slot) : IPlayerCommand
    {
        public bool Execute()
        {
            Hut.AssignCreature(Creature, Slot);
            return true;
        }
    }

    public sealed record EvictFromHutCommand(HutBuildingCmp Hut, CreatureCmp Creature) : IPlayerCommand
    {
        public bool Execute()
        {
            Creature.WakeUp();

            Hut.UnassignCreature(Creature);
            return true;
        }
    }
}
