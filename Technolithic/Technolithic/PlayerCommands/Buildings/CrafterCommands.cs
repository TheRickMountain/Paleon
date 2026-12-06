namespace Technolithic
{
    public sealed record AddCraftingRecipeCommand(int CrafterId, CraftingRecipe Recipe, int Count) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(CrafterId, out CrafterBuildingCmp crafter) == false)
                return false;

            crafter.AddCraftingRecipe(Recipe, Count);
            return true;
        }
    }

    public sealed record SubCraftingRecipeCommand(int CrafterId, CraftingRecipe Recipe, int Count) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(CrafterId, out CrafterBuildingCmp crafter) == false)
                return false;

            crafter.SubCraftingRecipe(Recipe, Count);
            return true;
        }
    }

    public sealed record RepeatCraftingRecipeCommand(int CrafterId, CraftingRecipe Recipe) : IPlayerCommand
    {
        public bool Execute()
        {
            if (GameplayScene.Entities.TryGet(CrafterId, out CrafterBuildingCmp crafter) == false)
                return false;

            crafter.RepeatCraftingRecipe(Recipe);
            return true;
        }
    }
}
