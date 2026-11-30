namespace Craftdig;

public class EntSyncItemSlotArrayComponent<N>(EntComponent component, ushort ordinal, EntSyncAudience audience, int maximumCount) :
    EntSyncComponent(component, ordinal, audience, maximumCount)
    where N : IComponent
{
    private const int SlotSize = sizeof(int) * 3;

    public override int ElementSize => SlotSize;
    public override bool Has(Ent ent) => ent.Has<ItemSlot[]?, N>();
    public override int Measure(Ent ent) => MeasureArray(ent.Get<ItemSlot[]?, N>()?.Length, SlotSize);

    public override void Write(Ent ent, Span<byte> destination, IEntSyncWriteResolver resolver)
    {
        var values = ent.Get<ItemSlot[]?, N>();
        BinaryPrimitives.WriteInt32LittleEndian(destination, values?.Length ?? -1);

        if (values == null)
            return;

        for (int i = 0; i < values.Length; i++)
        {
            var value = values[i];
            var slot = destination.Slice(sizeof(int) + i * SlotSize, SlotSize);
            BinaryPrimitives.WriteInt32LittleEndian(slot, value.Item == default ? -1 : resolver.ModuleIndex(value.Item));
            BinaryPrimitives.WriteInt32LittleEndian(slot[sizeof(int)..], value.Count);
            BinaryPrimitives.WriteInt32LittleEndian(slot[(sizeof(int) * 2)..], value.Damage);
        }
    }

    public override bool TryValidate(
        ReadOnlySpan<byte> source,
        IEntSyncReadValidator validator,
        out int size)
    {
        if (!TryMeasureArray(source, SlotSize, out int count, out size))
            return false;

        for (int i = 0; i < count; i++)
        {
            var slot = source.Slice(sizeof(int) + i * SlotSize, SlotSize);
            int index = BinaryPrimitives.ReadInt32LittleEndian(slot);
            int amount = BinaryPrimitives.ReadInt32LittleEndian(slot[sizeof(int)..]);
            int damage = BinaryPrimitives.ReadInt32LittleEndian(slot[(sizeof(int) * 2)..]);

            if (index != -1 && (index < 0 || !validator.IsModuleIndexValid(index)) || amount < 0 || damage < 0)
                return false;
        }

        return true;
    }

    public override int Read(EntMutIdx ent, ReadOnlySpan<byte> source, IEntSyncReadResolver resolver)
    {
        int count = BinaryPrimitives.ReadInt32LittleEndian(source);

        if (count == -1)
        {
            ent.Set<ItemSlot[]?, N>(null);
            return sizeof(int);
        }

        var values = ent.Get<ItemSlot[]?, N>();

        if (values == null || values.Length != count)
            values = new ItemSlot[count];

        for (int i = 0; i < count; i++)
        {
            var slot = source.Slice(sizeof(int) + i * SlotSize, SlotSize);
            int index = BinaryPrimitives.ReadInt32LittleEndian(slot);
            int amount = BinaryPrimitives.ReadInt32LittleEndian(slot[sizeof(int)..]);
            int damage = BinaryPrimitives.ReadInt32LittleEndian(slot[(sizeof(int) * 2)..]);
            values[i] = new(index == -1 ? default : resolver.ModuleEnt(index), amount, damage);
        }

        ent.Set<ItemSlot[]?, N>(values);
        return sizeof(int) + count * SlotSize;
    }

    public override void Unset(EntMutIdx ent) => ent.Unset<ItemSlot[]?, N>();

    public override void RegisterTracking(EntIdxContext context, Action<EntMutIdx, int> mark) =>
        context.OnWrite<ItemSlot[]?, N>(ent => mark(ent, Ordinal));
}
