namespace Craftdig;

public class EntSyncModuleComponent<N>(EntComponent component, ushort ordinal, EntSyncAudience audience, int maximumCount) :
    EntSyncComponent(component, ordinal, audience, maximumCount)
    where N : IComponent
{
    public override int ElementSize => sizeof(int);
    public override bool Has(Ent ent) => ent.Has<Ent, N>();
    public override int Measure(Ent ent) => sizeof(int);

    public override void Write(Ent ent, Span<byte> destination, IEntSyncWriteResolver resolver)
    {
        var value = ent.Get<Ent, N>();
        BinaryPrimitives.WriteInt32LittleEndian(destination, value == default ? -1 : resolver.ModuleIndex(value));
    }

    public override bool TryValidate(
        ReadOnlySpan<byte> source,
        IEntSyncReadValidator validator,
        out int size)
    {
        size = sizeof(int);

        if (source.Length < size)
            return false;

        int index = BinaryPrimitives.ReadInt32LittleEndian(source);
        return index == -1 || index >= 0 && validator.IsModuleIndexValid(index);
    }

    public override int Read(EntMutIdx ent, ReadOnlySpan<byte> source, IEntSyncReadResolver resolver)
    {
        int index = BinaryPrimitives.ReadInt32LittleEndian(source);
        ent.Set<Ent, N>(index == -1 ? default : resolver.ModuleEnt(index));
        return sizeof(int);
    }

    public override void Unset(EntMutIdx ent) => ent.Unset<Ent, N>();

    public override void RegisterTracking(EntIdxContext context, Action<EntMutIdx, int> mark) =>
        context.OnChange<Ent, N>((ent, in _) => mark(ent, Ordinal));
}
