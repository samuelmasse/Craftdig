namespace Craftdig;

public class WorldComponentEntMutIdxWriter<N>(WorldEntIndex entIndex) : SavedComponentWriter<EntMutIdx, N>
    where N : IComponent
{
    public override int Measure(Ent ent) => Unsafe.SizeOf<Guid>();
    public override bool CanRead(ReadOnlySpan<byte> data) => data.Length == Unsafe.SizeOf<Guid>() && entIndex.TryGet(new Guid(data), out _);

    public override void Write(Ent ent, Span<byte> buffer)
    {
        var value = ent.Get<EntMutIdx, N>();
        MemoryMarshal.Write(buffer, value.Id);
    }

    public override void Read(EntMutIdx ent, ReadOnlySpan<byte> buffer)
    {
        var id = MemoryMarshal.Read<Guid>(buffer);
        ent.Set<EntMutIdx, N>(entIndex[id]);
    }
}
