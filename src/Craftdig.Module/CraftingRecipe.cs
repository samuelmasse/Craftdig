namespace Craftdig;

public record class CraftingRecipe(Vec2i Size, Ent[] Pattern, Ent Result, int Count, bool AllowMirror)
{
    public bool MatchesShape(ReadOnlySpan<Ent> grid, int stride, Vec2i offset, bool mirror)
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

    public bool MatchesUnordered(ReadOnlySpan<Ent> items)
    {
        Span<ulong> failed = stackalloc ulong[8];
        return MatchMask(items, 0, 0, failed);
    }

    private bool MatchMask(ReadOnlySpan<Ent> items, int next, int used, Span<ulong> failed)
    {
        if (next == Pattern.Length)
            return true;

        if ((failed[used >> 6] & (1UL << (used & 63))) != 0)
            return false;

        for (int i = 0; i < items.Length; i++)
        {
            int bit = 1 << i;

            if ((used & bit) == 0 && Matches(Pattern[next], items[i]) && MatchMask(items, next + 1, used | bit, failed))
                return true;
        }

        failed[used >> 6] |= 1UL << (used & 63);
        return false;
    }

    private bool Matches(Ent ingredient, Ent item) =>
        ingredient == item || ingredient != default && item != default && item.IngredientGroup == ingredient;
}
