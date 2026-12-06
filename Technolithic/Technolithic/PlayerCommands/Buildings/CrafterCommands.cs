namespace Technolithic
{
    public sealed record AddCraftingRecipeCommand(CrafterBuildingCmp Crafter, CraftingRecipe Recipe, int Count) : IPlayerCommand
    {
        public bool Execute()
        {
            Crafter.AddCraftingRecipe(Recipe, Count);
            return true;
        }
    }

    public sealed record SubCraftingRecipeCommand(CrafterBuildingCmp Crafter, CraftingRecipe Recipe, int Count) : IPlayerCommand
    {
        public bool Execute()
        {
            Crafter.SubCraftingRecipe(Recipe, Count);
            return true;
        }
    }

    public sealed record RepeatCraftingRecipeCommand(CrafterBuildingCmp Crafter, CraftingRecipe Recipe) : IPlayerCommand
    {
        public bool Execute()
        {
            Crafter.RepeatCraftingRecipe(Recipe);
            return true;
        }
    }
}
