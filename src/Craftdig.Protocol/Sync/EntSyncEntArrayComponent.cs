namespace Craftdig;

public class EntSyncEntArrayComponent<N>(EntComponent component, ushort ordinal, EntSyncAudience audience, int maximumCount) :
    EntSyncComponent(component, ordinal, audience, maximumCount)
    where N : IComponent
{
    private const int EntIdSize = 16;

    public override int ElementSize => EntIdSize;
    public override bool Has(Ent ent) => ent.Has<EntMutIdx[]?, N>();
    public override int Measure(Ent ent) => MeasureArray(ent.Get<EntMutIdx[]?, N>()?.Length, EntIdSize);

    public override void Write(Ent ent, Span<byte> destination, IEntSyncWriteResolver resolver)
    {
        var values = ent.Get<EntMutIdx[]?, N>();
        BinaryPrimitives.WriteInt32LittleEndian(destination, values?.Length ?? -1);

        if (values == null)
            return;

        for (int i = 0; i < values.Length; i++)
        {
            var value = values[i];
            var id = value == default ? Guid.Empty : resolver.EntId(value);
            MemoryMarshal.Write(destination[(sizeof(int) + i * EntIdSize)..], in id);
        }
    }

    public override bool TryValidate(
        ReadOnlySpan<byte> source,
        IEntSyncReadValidator validator,
        out int size)
    {
        if (!TryMeasureArray(source, EntIdSize, out int count, out size))
            return false;

        for (int i = 0; i < count; i++)
        {
            var id = MemoryMarshal.Read<Guid>(source[(sizeof(int) + i * EntIdSize)..]);

            if (id != Guid.Empty && !validator.IsEntIdValid(id))
                return false;
        }

        return true;
    }

    public override int Read(EntMutIdx ent, ReadOnlySpan<byte> source, IEntSyncReadResolver resolver)
    {
        int count = BinaryPrimitives.ReadInt32LittleEndian(source);

        if (count == -1)
        {
            ent.Set<EntMutIdx[]?, N>(null);
            return sizeof(int);
        }

        var values = ent.Get<EntMutIdx[]?, N>();

        if (values == null || values.Length != count)
            values = new EntMutIdx[count];

        for (int i = 0; i < count; i++)
        {
            var id = MemoryMarshal.Read<Guid>(source[(sizeof(int) + i * EntIdSize)..]);
            values[i] = id == Guid.Empty ? default : resolver.Ent(id);
        }

        ent.Set<EntMutIdx[]?, N>(values);
        return sizeof(int) + count * EntIdSize;
    }

    public override void Unset(EntMutIdx ent) => ent.Unset<EntMutIdx[]?, N>();

    public override void RegisterTracking(EntIdxContext context, Action<EntMutIdx, int> mark) =>
        context.OnWrite<EntMutIdx[]?, N>(ent => mark(ent, Ordinal));
}
