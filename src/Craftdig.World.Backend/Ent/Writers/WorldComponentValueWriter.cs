namespace Craftdig;

public class WorldComponentValueWriter<T, N> : SavedComponentWriter<T, N>
    where T : unmanaged
    where N : IComponent
{
    public override int Measure(Ent ent) => Unsafe.SizeOf<T>();
    public override bool CanRead(ReadOnlySpan<byte> data) => data.Length == Unsafe.SizeOf<T>();

    public override void Write(Ent ent, Span<byte> buffer)
    {
        var value = ent.Get<T, N>();
        MemoryMarshal.Write(buffer, in value);
    }

    public override void Read(EntMutIdx ent, ReadOnlySpan<byte> buffer)
    {
        var value = MemoryMarshal.Read<T>(buffer);
        ent.Set<T, N>(value);
    }
}
