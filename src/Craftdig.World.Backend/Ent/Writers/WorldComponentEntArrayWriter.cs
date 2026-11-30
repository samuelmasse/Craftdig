namespace Craftdig;

public class WorldComponentEntArrayWriter<N>(WorldModuleIndices indices) : WorldComponentArrayWriter<Ent, N>
    where N : IComponent
{
    public override bool CanRead(ReadOnlySpan<byte> data)
    {
        if (!HasArrayLength(data, sizeof(int)))
            return false;

        int count = BinaryPrimitives.ReadInt32LittleEndian(data);

        for (int i = 0; i < count; i++)
        {
            int index = BinaryPrimitives.ReadInt32LittleEndian(data[((i + 1) * sizeof(int))..]);

            if (index != 0 && !indices.Contains(index))
                return false;
        }

        return true;
    }

    public override int Measure(Ent ent) => sizeof(int) * (1 + (ent.Get<Ent[]?, N>()?.Length ?? 0));

    public override void Write(Ent ent, Span<byte> buffer)
    {
        var values = ent.Get<Ent[]?, N>();
        BinaryPrimitives.WriteInt32LittleEndian(buffer, values?.Length ?? -1);

        if (values == null)
            return;

        for (int i = 0; i < values.Length; i++)
        {
            var value = values[i];
            int index = value == default ? 0 : value.ModuleName != null ? indices[value] :
                throw new InvalidDataException($"Saved Ent[] component {typeof(N).Name} only supports module Ents.");
            BinaryPrimitives.WriteInt32LittleEndian(buffer[((i + 1) * sizeof(int))..], index);
        }
    }

    public override void Read(EntMutIdx ent, ReadOnlySpan<byte> buffer)
    {
        int count = BinaryPrimitives.ReadInt32LittleEndian(buffer);

        if (count == -1)
        {
            ent.Set<Ent[]?, N>(null);
            return;
        }

        if (count < 0 || buffer.Length != sizeof(int) * (1L + count))
            throw new InvalidDataException("Expected an inventory array of saved module indices.");

        var values = new Ent[count];

        for (int i = 0; i < count; i++)
        {
            int index = BinaryPrimitives.ReadInt32LittleEndian(buffer[((i + 1) * sizeof(int))..]);

            if (index != 0)
                values[i] = indices[index];
        }

        ent.Set<Ent[]?, N>(values);
    }
}
