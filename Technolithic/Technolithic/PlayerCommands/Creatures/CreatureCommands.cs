namespace Technolithic
{
    public sealed record SetHuntCommand(AnimalCmp Animal, bool Hunt) : IPlayerCommand
    {
        public bool Execute()
        {
            Animal.Hunt = Hunt;
            return true;
        }
    }

    public sealed record SetSlaughterCommand(AnimalCmp Animal, bool Slaughter) : IPlayerCommand
    {
        public bool Execute()
        {
            Animal.Slaughter = Slaughter;
            return true;
        }
    }

    public sealed record SetDomesticateCommand(AnimalCmp Animal, bool Domesticate) : IPlayerCommand
    {
        public bool Execute()
        {
            Animal.Domesticate = Domesticate;
            return true;
        }
    }

    public sealed record SetGatherProductCommand(AnimalCmp Animal, bool Gather) : IPlayerCommand
    {
        public bool Execute()
        {
            Animal.GatherProduct = Gather;
            return true;
        }
    }

    public sealed record RenameCreatureCommand(CreatureCmp Creature, string Name) : IPlayerCommand
    {
        public bool Execute()
        {
            Creature.Rename(Name);
            return true;
        }
    }

    public sealed record WakeUpCreatureCommand(CreatureCmp Creature) : IPlayerCommand
    {
        public bool Execute()
        {
            Creature.WakeUp();
            return true;
        }
    }

    // Makes the pet follow the owner, or frees it if it already does. Previous pairs of both are broken.
    public sealed record TogglePetCommand(CreatureCmp Owner, CreatureCmp Pet) : IPlayerCommand
    {
        public bool Execute()
        {
            if (Pet.Parent == null)
            {
                Pet.Parent = Owner;

                if (Owner.Child != null)
                {
                    Owner.Child.Parent = null;
                }

                Owner.Child = Pet;
            }
            else if (Pet.Parent == Owner)
            {
                Pet.Parent = null;
                Owner.Child = null;
            }
            else
            {
                if(Pet.Parent != null)
                {
                    Pet.Parent.Child = null;
                }

                Pet.Parent = Owner;

                if(Owner.Child != null)
                {
                    Owner.Child.Parent = null;
                }

                Owner.Child = Pet;
            }

            return true;
        }
    }

    // Throws a tool or clothes on the creature's tile.
    public sealed record DropEquipmentCommand(CreatureCmp Creature, Item Item) : IPlayerCommand
    {
        public bool Execute()
        {
            CreatureEquipment creatureEquipment = Creature.CreatureEquipment;
            Tile tile = Creature.Movement.CurrentTile;

            if (Item.Tool != null)
            {
                ItemContainer toolItemContainer = creatureEquipment.ToolItemContainer;

                if (toolItemContainer != null)
                {
                    // Попытка снять инструмент, который используется на данный момент
                    if (toolItemContainer.Item.Tool.ToolType == Item.Tool.ToolType)
                    {
                        Creature.CancelLabor();
                    }
                }

                creatureEquipment.ThrowTool(Item.Tool.ToolType, tile);
            }
            else if (Item.Outfit != null)
            {
                if (Item.Outfit.IsTop)
                {
                    creatureEquipment.ThrowTopClothing(tile);
                }
                else
                {
                    creatureEquipment.ThrowClothing(tile);
                }
            }

            return true;
        }
    }
}
