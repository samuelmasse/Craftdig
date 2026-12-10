namespace Craftdig;

[Module]
public class ModuleCraftingRecipes
{
    private readonly List<CraftingRecipe> recipes = [];

    public ReadOnlySpan<CraftingRecipe> All => CollectionsMarshal.AsSpan(recipes);

    public void AddShaped(Vec2i size, ReadOnlySpan<Ent> pattern, Ent result, int count) =>
        AddShaped(size, pattern, result, count, false);

    public void AddShaped(Vec2i size, ReadOnlySpan<Ent> pattern, Ent result, int count, bool allowMirror)
    {
        if (size.X is < 1 or > 3 || size.Y is < 1 or > 3 || pattern.Length != size.X * size.Y)
            throw new ArgumentException("A crafting pattern must fit the 3 by 3 grid.");

        if (!HasIngredient(pattern))
            throw new ArgumentException("A shaped recipe requires an ingredient.");

        Add(new(size, pattern.ToArray(), result, count, allowMirror));
    }

    public void AddShapeless(ReadOnlySpan<Ent> ingredients, Ent result, int count)
    {
        if (ingredients.Length is < 1 or > 9 || HasEmpty(ingredients))
            throw new ArgumentException("A shapeless recipe requires one to nine ingredients.");

        Add(new(default, ingredients.ToArray(), result, count, false));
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
                if (count == recipe.Pattern.Length && recipe.MatchesUnordered(occupied[..count]))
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

    private void Add(CraftingRecipe recipe)
    {
        if (recipe.Result == default || recipe.Count < 1 || recipe.Count > recipe.Result.MaxStack)
            throw new ArgumentException("A recipe must produce one valid item stack.");

        recipes.Add(recipe);
    }

    private bool HasIngredient(ReadOnlySpan<Ent> items)
    {
        foreach (var item in items)
        {
            if (item != default)
                return true;
        }

        return false;
    }

    private bool HasEmpty(ReadOnlySpan<Ent> items)
    {
        foreach (var item in items)
        {
            if (item == default)
                return true;
        }

        return false;
    }
}
