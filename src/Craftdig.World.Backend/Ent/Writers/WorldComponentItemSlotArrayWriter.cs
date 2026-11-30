namespace Craftdig;

public class WorldComponentItemSlotArrayWriter<N>(WorldModuleIndices indices) : WorldComponentArrayWriter<ItemSlot, N>
    where N : IComponent
{
    private const int SlotSize = sizeof(int) * 3;

    public override bool CanRead(ReadOnlySpan<byte> data)
    {
        if (!HasArrayLength(data, SlotSize))
            return false;

        int count = BinaryPrimitives.ReadInt32LittleEndian(data);

        for (int i = 0; i < count; i++)
        {
            var slot = data.Slice(sizeof(int) + i * SlotSize, SlotSize);
            int index = BinaryPrimitives.ReadInt32LittleEndian(slot);
            int amount = BinaryPrimitives.ReadInt32LittleEndian(slot[sizeof(int)..]);
            int damage = BinaryPrimitives.ReadInt32LittleEndian(slot[(sizeof(int) * 2)..]);

            if ((index != 0 && !indices.Contains(index)) || amount < 0 || damage < 0)
                return false;
        }

        return true;
    }

    public override int Measure(Ent ent) => sizeof(int) + (ent.Get<ItemSlot[]?, N>()?.Length ?? 0) * SlotSize;

    public override void Write(Ent ent, Span<byte> buffer)
    {
        var values = ent.Get<ItemSlot[]?, N>();
        BinaryPrimitives.WriteInt32LittleEndian(buffer, values?.Length ?? -1);

        if (values == null)
            return;

        for (int i = 0; i < values.Length; i++)
        {
            var value = values[i];
            int index = value.Item == default ? 0 : indices[value.Item];
            var slot = buffer.Slice(sizeof(int) + i * SlotSize, SlotSize);
            BinaryPrimitives.WriteInt32LittleEndian(slot, index);
            BinaryPrimitives.WriteInt32LittleEndian(slot[sizeof(int)..], value.Count);
            BinaryPrimitives.WriteInt32LittleEndian(slot[(sizeof(int) * 2)..], value.Damage);
        }
    }

    public override void Read(EntMutIdx ent, ReadOnlySpan<byte> buffer)
    {
        int count = BinaryPrimitives.ReadInt32LittleEndian(buffer);

        if (count == -1)
        {
            ent.Set<ItemSlot[]?, N>(null);
            return;
        }

        var values = new ItemSlot[count];

        for (int i = 0; i < count; i++)
        {
            var slot = buffer.Slice(sizeof(int) + i * SlotSize, SlotSize);
            int index = BinaryPrimitives.ReadInt32LittleEndian(slot);
            int amount = BinaryPrimitives.ReadInt32LittleEndian(slot[sizeof(int)..]);
            int damage = BinaryPrimitives.ReadInt32LittleEndian(slot[(sizeof(int) * 2)..]);
            values[i] = new(index == 0 ? default : indices[index], amount, damage);
        }

        ent.Set<ItemSlot[]?, N>(values);
    }
}
