namespace Craftdig;

public class EntSyncModuleArrayComponent<N>(EntComponent component, ushort ordinal, EntSyncAudience audience, int maximumCount) :
    EntSyncComponent(component, ordinal, audience, maximumCount)
    where N : IComponent
{
    public override int ElementSize => sizeof(int);
    public override bool Has(Ent ent) => ent.Has<Ent[]?, N>();
    public override int Measure(Ent ent) => MeasureArray(ent.Get<Ent[]?, N>()?.Length, sizeof(int));

    public override void Write(Ent ent, Span<byte> destination, IEntSyncWriteResolver resolver)
    {
        var values = ent.Get<Ent[]?, N>();
        BinaryPrimitives.WriteInt32LittleEndian(destination, values?.Length ?? -1);

        if (values == null)
            return;

        for (int i = 0; i < values.Length; i++)
        {
            var value = values[i];
            BinaryPrimitives.WriteInt32LittleEndian(
                destination[(sizeof(int) + i * sizeof(int))..],
                value == default ? -1 : resolver.ModuleIndex(value));
        }
    }

    public override bool TryValidate(
        ReadOnlySpan<byte> source,
        IEntSyncReadValidator validator,
        out int size)
    {
        if (!TryMeasureArray(source, sizeof(int), out int count, out size))
            return false;

        for (int i = 0; i < count; i++)
        {
            int index = BinaryPrimitives.ReadInt32LittleEndian(source[(sizeof(int) + i * sizeof(int))..]);

            if (index != -1 && (index < 0 || !validator.IsModuleIndexValid(index)))
                return false;
        }

        return true;
    }

    public override int Read(EntMutIdx ent, ReadOnlySpan<byte> source, IEntSyncReadResolver resolver)
    {
        int count = BinaryPrimitives.ReadInt32LittleEndian(source);

        if (count == -1)
        {
            ent.Set<Ent[]?, N>(null);
            return sizeof(int);
        }

        var values = ent.Get<Ent[]?, N>();

        if (values == null || values.Length != count)
            values = new Ent[count];

        for (int i = 0; i < count; i++)
        {
            int index = BinaryPrimitives.ReadInt32LittleEndian(source[(sizeof(int) + i * sizeof(int))..]);
            values[i] = index == -1 ? default : resolver.ModuleEnt(index);
        }

        ent.Set<Ent[]?, N>(values);
        return sizeof(int) + count * sizeof(int);
    }

    public override void Unset(EntMutIdx ent) => ent.Unset<Ent[]?, N>();

    public override void RegisterTracking(EntIdxContext context, Action<EntMutIdx, int> mark) =>
        context.OnWrite<Ent[]?, N>(ent => mark(ent, Ordinal));
}
