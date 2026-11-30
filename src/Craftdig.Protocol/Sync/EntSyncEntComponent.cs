namespace Craftdig;

public class EntSyncEntComponent<N>(EntComponent component, ushort ordinal, EntSyncAudience audience, int maximumCount) :
    EntSyncComponent(component, ordinal, audience, maximumCount)
    where N : IComponent
{
    private const int EntIdSize = 16;

    public override int ElementSize => EntIdSize;
    public override bool Has(Ent ent) => ent.Has<EntMutIdx, N>();
    public override int Measure(Ent ent) => EntIdSize;

    public override void Write(Ent ent, Span<byte> destination, IEntSyncWriteResolver resolver)
    {
        var value = ent.Get<EntMutIdx, N>();
        var id = value == default ? Guid.Empty : resolver.EntId(value);
        MemoryMarshal.Write(destination, in id);
    }

    public override bool TryValidate(
        ReadOnlySpan<byte> source,
        IEntSyncReadValidator validator,
        out int size)
    {
        size = EntIdSize;

        if (source.Length < size)
            return false;

        var id = MemoryMarshal.Read<Guid>(source);
        return id == Guid.Empty || validator.IsEntIdValid(id);
    }

    public override int Read(EntMutIdx ent, ReadOnlySpan<byte> source, IEntSyncReadResolver resolver)
    {
        var id = MemoryMarshal.Read<Guid>(source);
        ent.Set<EntMutIdx, N>(id == Guid.Empty ? default : resolver.Ent(id));
        return EntIdSize;
    }

    public override void Unset(EntMutIdx ent) => ent.Unset<EntMutIdx, N>();

    public override void RegisterTracking(EntIdxContext context, Action<EntMutIdx, int> mark) =>
        context.OnChange<EntMutIdx, N>((ent, in _) => mark(ent, Ordinal));
}
