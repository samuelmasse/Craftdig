namespace Craftdig;

public class WorldComponentEntWriter<N>(WorldModuleIndices indices) : SavedComponentWriter<Ent, N>
    where N : IComponent
{
    public override int Measure(Ent ent) => sizeof(int);

    public override bool CanRead(ReadOnlySpan<byte> data)
    {
        if (data.Length != sizeof(int))
            return false;

        int index = BinaryPrimitives.ReadInt32LittleEndian(data);
        return index == 0 || indices.Contains(index);
    }

    public override void Write(Ent ent, Span<byte> buffer)
    {
        var value = ent.Get<Ent, N>();

        if (value == default)
            BinaryPrimitives.WriteInt32LittleEndian(buffer, 0);
        else if (value.ModuleName != null)
            BinaryPrimitives.WriteInt32LittleEndian(buffer, indices[value]);
        else throw new InvalidDataException($"Saved Ent component {typeof(N).Name} only supports module Ents.");
    }

    public override void Read(EntMutIdx ent, ReadOnlySpan<byte> buffer)
    {
        int index = BinaryPrimitives.ReadInt32LittleEndian(buffer);
        ent.Set<Ent, N>(index == 0 ? default : indices[index]);
    }
}
