namespace Craftdig;

public readonly record struct ItemSlot(Ent Item, int Count, int Damage = 0)
{
    public ItemSlot WithCount(int count) => count <= 0 ? default : this with { Count = count };
}
