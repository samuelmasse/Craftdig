namespace Craftdig;

public readonly record struct InventoryDistribution(ulong Mask, InventoryClick Click)
{
    public int Count => BitOperations.PopCount(Mask);

    public int Addition(ItemSlot cursor, ItemSlot target)
    {
        int share = Click == InventoryClick.Secondary ? 1 : cursor.Count / Count;
        return Math.Min(share, Slots.Space(target, cursor.Item));
    }
}
