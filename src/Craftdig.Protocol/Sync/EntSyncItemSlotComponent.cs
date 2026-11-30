namespace Craftdig;

public class EntSyncItemSlotComponent<N>(EntComponent component, ushort ordinal, EntSyncAudience audience, int maximumCount) :
    EntSyncComponent(component, ordinal, audience, maximumCount)
    where N : IComponent
{
    private const int SlotSize = sizeof(int) * 3;

    public override int ElementSize => SlotSize;
    public override bool Has(Ent ent) => ent.Has<ItemSlot, N>();
    public override int Measure(Ent ent) => SlotSize;

    public override void Write(Ent ent, Span<byte> destination, IEntSyncWriteResolver resolver)
    {
        var slot = ent.Get<ItemSlot, N>();
        BinaryPrimitives.WriteInt32LittleEndian(destination, slot.Item == default ? -1 : resolver.ModuleIndex(slot.Item));
        BinaryPrimitives.WriteInt32LittleEndian(destination[sizeof(int)..], slot.Count);
        BinaryPrimitives.WriteInt32LittleEndian(destination[(sizeof(int) * 2)..], slot.Damage);
    }

    public override bool TryValidate(
        ReadOnlySpan<byte> source,
        IEntSyncReadValidator validator,
        out int size)
    {
        size = SlotSize;

        if (source.Length < size)
            return false;

        int index = BinaryPrimitives.ReadInt32LittleEndian(source);
        int count = BinaryPrimitives.ReadInt32LittleEndian(source[sizeof(int)..]);
        int damage = BinaryPrimitives.ReadInt32LittleEndian(source[(sizeof(int) * 2)..]);
        return (index == -1 || index >= 0 && validator.IsModuleIndexValid(index)) && count >= 0 && damage >= 0;
    }

    public override int Read(EntMutIdx ent, ReadOnlySpan<byte> source, IEntSyncReadResolver resolver)
    {
        int index = BinaryPrimitives.ReadInt32LittleEndian(source);
        int count = BinaryPrimitives.ReadInt32LittleEndian(source[sizeof(int)..]);
        int damage = BinaryPrimitives.ReadInt32LittleEndian(source[(sizeof(int) * 2)..]);
        ent.Set<ItemSlot, N>(new(index == -1 ? default : resolver.ModuleEnt(index), count, damage));
        return SlotSize;
    }

    public override void Unset(EntMutIdx ent) => ent.Unset<ItemSlot, N>();

    public override void RegisterTracking(EntIdxContext context, Action<EntMutIdx, int> mark) =>
        context.OnChange<ItemSlot, N>((ent, in _) => mark(ent, Ordinal));
}
