namespace Craftdig;

public class EntSyncUnmanagedComponent<T, N>(EntComponent component, ushort ordinal, EntSyncAudience audience, int maximumCount) :
    EntSyncComponent(component, ordinal, audience, maximumCount)
    where T : unmanaged
    where N : IComponent
{
    public override int ElementSize => Unsafe.SizeOf<T>();
    public override bool Has(Ent ent) => ent.Has<T, N>();
    public override int Measure(Ent ent) => Unsafe.SizeOf<T>();

    public override void Write(Ent ent, Span<byte> destination, IEntSyncWriteResolver resolver)
    {
        var value = ent.Get<T, N>();
        MemoryMarshal.Write(destination, in value);
    }

    public override bool TryValidate(
        ReadOnlySpan<byte> source,
        IEntSyncReadValidator validator,
        out int size)
    {
        size = Unsafe.SizeOf<T>();
        return source.Length >= size;
    }

    public override int Read(EntMutIdx ent, ReadOnlySpan<byte> source, IEntSyncReadResolver resolver)
    {
        var value = MemoryMarshal.Read<T>(source);
        ent.Set<T, N>(value);
        return Unsafe.SizeOf<T>();
    }

    public override void Unset(EntMutIdx ent) => ent.Unset<T, N>();

    public override void RegisterTracking(EntIdxContext context, Action<EntMutIdx, int> mark) =>
        context.OnChange<T, N>((ent, in _) => mark(ent, Ordinal));
}
