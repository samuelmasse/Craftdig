namespace Craftdig;

public class WorldComponentArrayWriter<T, N> : SavedComponentWriter<T[]?, N>
    where T : unmanaged
    where N : IComponent
{
    public override void Copy(Ent source, EntMutIdx destination)
    {
        var values = source.Get<T[]?, N>();
        destination.Set<T[]?, N>(values == null ? null : [.. values]);
    }

    public override void Track(EntIdxContext context, EntPersister persister, int index) =>
        context.OnWrite<T[]?, N>(ent => persister.MarkDirty(ent, index));

    public override bool CanRead(ReadOnlySpan<byte> data) => HasArrayLength(data, Unsafe.SizeOf<T>());

    public override int Measure(Ent ent)
    {
        var values = ent.Get<T[]?, N>();
        return sizeof(int) + (values?.Length ?? 0) * Unsafe.SizeOf<T>();
    }

    public override void Write(Ent ent, Span<byte> buffer)
    {
        var values = ent.Get<T[]?, N>();

        if (values != null)
        {
            BinaryPrimitives.WriteInt32LittleEndian(buffer, values.Length);
            MemoryMarshal.AsBytes(values.AsSpan()).CopyTo(buffer[sizeof(int)..]);
        }
        else BinaryPrimitives.WriteInt32LittleEndian(buffer, -1);
    }

    public override void Read(EntMutIdx ent, ReadOnlySpan<byte> buffer)
    {
        int count = BinaryPrimitives.ReadInt32LittleEndian(buffer);

        if (count >= 0)
        {
            var values = new T[count];
            var bytes = MemoryMarshal.AsBytes(values.AsSpan());
            buffer[sizeof(int)..].CopyTo(bytes);
            ent.Set<T[]?, N>(values);
        }
        else ent.Set<T[]?, N>(null);
    }

    protected bool HasArrayLength(ReadOnlySpan<byte> data, int itemSize)
    {
        if (data.Length < sizeof(int))
            return false;

        int count = BinaryPrimitives.ReadInt32LittleEndian(data);
        return count == -1 ? data.Length == sizeof(int) : count >= 0 && sizeof(int) + (long)count * itemSize == data.Length;
    }
}
