namespace Craftdig;

public readonly record struct ItemSlot(Ent Item, int Count, int Damage)
{
    public ItemSlot(Ent item, int count) : this(item, count, 0) { }

    public ItemSlot WithCount(int count) => count <= 0 ? default : this with { Count = count };
}
