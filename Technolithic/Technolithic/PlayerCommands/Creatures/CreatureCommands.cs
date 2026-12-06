namespace Technolithic
{
    public sealed record SetHuntCommand(int AnimalId, bool Hunt) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(AnimalId, out AnimalCmp animal) == false)
                return false;

            animal.Hunt = Hunt;
            return true;
        }
    }

    public sealed record SetSlaughterCommand(int AnimalId, bool Slaughter) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(AnimalId, out AnimalCmp animal) == false)
                return false;

            animal.Slaughter = Slaughter;
            return true;
        }
    }

    public sealed record SetDomesticateCommand(int AnimalId, bool Domesticate) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(AnimalId, out AnimalCmp animal) == false)
                return false;

            animal.Domesticate = Domesticate;
            return true;
        }
    }

    public sealed record SetGatherProductCommand(int AnimalId, bool Gather) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(AnimalId, out AnimalCmp animal) == false)
                return false;

            animal.GatherProduct = Gather;
            return true;
        }
    }

    public sealed record RenameCreatureCommand(int CreatureId, string Name) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(CreatureId, out CreatureCmp creature) == false)
                return false;

            creature.Rename(Name);
            return true;
        }
    }

    public sealed record WakeUpCreatureCommand(int CreatureId) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(CreatureId, out CreatureCmp creature) == false)
                return false;

            creature.WakeUp();
            return true;
        }
    }

    // Makes the pet follow the owner, or frees it if it already does. Previous pairs of both are broken.
    public sealed record TogglePetCommand(int OwnerId, int PetId) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(OwnerId, out CreatureCmp owner) == false
                || GameplayScene.Entities.TryGet(PetId, out CreatureCmp pet) == false)
            {
                return false;
            }

            if (pet.Parent == null)
            {
                pet.Parent = owner;

                if (owner.Child != null)
                {
                    owner.Child.Parent = null;
                }

                owner.Child = pet;
            }
            else if (pet.Parent == owner)
            {
                pet.Parent = null;
                owner.Child = null;
            }
            else
            {
                if(pet.Parent != null)
                {
                    pet.Parent.Child = null;
                }

                pet.Parent = owner;

                if(owner.Child != null)
                {
                    owner.Child.Parent = null;
                }

                owner.Child = pet;
            }

            return true;
        }
    }

    // Throws a tool or clothes on the creature's tile.
    public sealed record DropEquipmentCommand(int CreatureId, Item Item) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(CreatureId, out CreatureCmp creature) == false)
                return false;

            CreatureEquipment creatureEquipment = creature.CreatureEquipment;
            Tile tile = creature.Movement.CurrentTile;

            if (Item.Tool != null)
            {
                ItemContainer toolItemContainer = creatureEquipment.ToolItemContainer;

                if (toolItemContainer != null)
                {
                    // Попытка снять инструмент, который используется на данный момент
                    if (toolItemContainer.Item.Tool.ToolType == Item.Tool.ToolType)
                    {
                        creature.CancelLabor();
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
