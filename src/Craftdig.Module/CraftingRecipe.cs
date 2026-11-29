namespace Craftdig;

public record class CraftingRecipe(Vec2i Size, Ent[] Pattern, Ent Result, int Count, bool AllowMirror)
{
    internal bool MatchesShape(ReadOnlySpan<Ent> grid, int stride, Vec2i offset, bool mirror)
    {
        for (int y = 0; y < Size.Y; y++)
        {
            for (int x = 0; x < Size.X; x++)
            {
                var ingredient = Pattern[y * Size.X + (mirror ? Size.X - 1 - x : x)];
                var item = grid[(offset.Y + y) * stride + offset.X + x];

                if (!Matches(ingredient, item))
                    return false;
            }
        }

        return true;
    }

    internal bool MatchesUnordered(ReadOnlySpan<Ent> items, int next, int used)
    {
        if (next == Pattern.Length)
            return true;

        for (int i = 0; i < items.Length; i++)
        {
            int bit = 1 << i;

            if ((used & bit) == 0 && Matches(Pattern[next], items[i]) && MatchesUnordered(items, next + 1, used | bit))
                return true;
        }

        return false;
    }

    private static bool Matches(Ent ingredient, Ent item) =>
        ingredient == item || ingredient != default && item != default && item.IngredientGroup == ingredient;
}
