namespace Craftdig;

public class WorldComponentItemSlotWriter<N>(WorldModuleIndices indices) : SavedComponentWriter<ItemSlot, N>
    where N : IComponent
{
    private const int SlotSize = sizeof(int) * 3;

    public override int Measure(Ent ent) => SlotSize;

    public override bool CanRead(ReadOnlySpan<byte> data)
    {
        if (data.Length != SlotSize)
            return false;

        int index = BinaryPrimitives.ReadInt32LittleEndian(data);
        int count = BinaryPrimitives.ReadInt32LittleEndian(data[sizeof(int)..]);
        int damage = BinaryPrimitives.ReadInt32LittleEndian(data[(sizeof(int) * 2)..]);
        return (index == 0 || indices.Contains(index)) && count >= 0 && damage >= 0;
    }

    public override void Write(Ent ent, Span<byte> buffer)
    {
        var slot = ent.Get<ItemSlot, N>();
        int index = slot.Item == default ? 0 : indices[slot.Item];
        BinaryPrimitives.WriteInt32LittleEndian(buffer, index);
        BinaryPrimitives.WriteInt32LittleEndian(buffer[sizeof(int)..], slot.Count);
        BinaryPrimitives.WriteInt32LittleEndian(buffer[(sizeof(int) * 2)..], slot.Damage);
    }

    public override void Read(EntMutIdx ent, ReadOnlySpan<byte> buffer)
    {
        int index = BinaryPrimitives.ReadInt32LittleEndian(buffer);
        int count = BinaryPrimitives.ReadInt32LittleEndian(buffer[sizeof(int)..]);
        int damage = BinaryPrimitives.ReadInt32LittleEndian(buffer[(sizeof(int) * 2)..]);
        var item = index == 0 ? default : indices[index];
        ent.Set<ItemSlot, N>(new(item, count, damage));
    }
}
