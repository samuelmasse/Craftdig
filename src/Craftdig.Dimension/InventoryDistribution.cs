namespace Craftdig;

public readonly record struct InventoryDistribution(UInt128 Mask, InventoryClick Click)
{
    public int Count => (int)UInt128.PopCount(Mask);

    public int Addition(ItemSlot cursor, ItemSlot target)
    {
        int share = Click == InventoryClick.Secondary ? 1 : cursor.Count / Count;
        return Math.Min(share, Slots.Space(target, cursor.Item));
    }
}
