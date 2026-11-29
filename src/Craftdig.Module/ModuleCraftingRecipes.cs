namespace Craftdig;

[Module]
public class ModuleCraftingRecipes
{
    private readonly List<CraftingRecipe> recipes = [];

    public void AddShaped(Vec2i size, Ent[] pattern, Ent result, int count, bool allowMirror = false)
    {
        if (size.X is < 1 or > 3 || size.Y is < 1 or > 3 || pattern.Length != size.X * size.Y)
            throw new ArgumentException("A crafting pattern must fit the 3 by 3 grid.");

        if (Array.TrueForAll(pattern, item => item == default))
            throw new ArgumentException("A shaped recipe requires an ingredient.");

        Add(new(size, pattern, result, count, allowMirror));
    }

    public void AddShapeless(Ent[] ingredients, Ent result, int count)
    {
        if (ingredients.Length is < 1 or > 9 || Array.IndexOf(ingredients, default) >= 0)
            throw new ArgumentException("A shapeless recipe requires one to nine ingredients.");

        Add(new(default, ingredients, result, count, false));
    }

    private void Add(CraftingRecipe recipe)
    {
        if (recipe.Result == default || recipe.Count < 1 || recipe.Count > recipe.Result.MaxStack)
            throw new ArgumentException("A recipe must produce one valid item stack.");

        recipes.Add(recipe);
    }

    public CraftingRecipe? Match(ReadOnlySpan<Ent> grid, int size)
    {
        var min = new Vec2i(size);
        var max = new Vec2i(-1);
        Span<Ent> occupied = stackalloc Ent[9];
        int count = 0;

        for (int i = 0; i < size * size; i++)
        {
            if (grid[i] == default)
                continue;

            var loc = new Vec2i(i % size, i / size);
            min = Vec2i.Min(min, loc);
            max = Vec2i.Max(max, loc);
            occupied[count++] = grid[i];
        }

        if (count == 0)
            return null;

        foreach (var recipe in recipes)
        {
            if (recipe.Size == default)
            {
                if (count == recipe.Pattern.Length && recipe.MatchesUnordered(occupied[..count], 0, 0))
                    return recipe;
            }
            else if (recipe.Size == max - min + Vec2i.One)
            {
                if (recipe.MatchesShape(grid, size, min, false) || recipe.AllowMirror && recipe.MatchesShape(grid, size, min, true))
                    return recipe;
            }
        }

        return null;
    }
}
