namespace Craftdig;

[World]
public class WorldSavedComponents(WorldComponentWriters writers)
{
    public WorldComponentWriters Writers => writers;

    public void Copy(Ent source, EntMutIdx destination, ReadOnlySpan<int> indices)
    {
        foreach (int index in indices)
        {
            var writer = writers[index];

            if (writer.Has(source))
                writer.Copy(source, destination);
        }
    }

    public int Measure(Ent ent, ReadOnlySpan<int> indices)
    {
        int bytes = 0;

        foreach (int index in indices)
        {
            var writer = writers[index];

            if (writer.Has(ent))
                bytes += 2 * sizeof(int) + writer.Measure(ent);
        }

        return bytes;
    }

    public void Write(EntMutIdx ent, ReadOnlySpan<int> indices, Span<byte> data, int offset, bool trackLocations)
    {
        foreach (int index in indices)
        {
            var writer = writers[index];

            if (!writer.Has(ent))
            {
                if (trackLocations)
                    writer.WritePloc(ent, null);

                continue;
            }

            int length = writer.Measure(ent);
            BinaryPrimitives.WriteInt32LittleEndian(data[offset..], index);
            BinaryPrimitives.WriteInt32LittleEndian(data[(offset + sizeof(int))..], length);
            offset += 2 * sizeof(int);
            writer.Write(ent, data.Slice(offset, length));

            if (trackLocations)
                writer.WritePloc(ent, new(offset, length));

            offset += length;
        }
    }

    public string? Validate(ReadOnlySpan<byte> data, int start, ReadOnlySpan<int> allowed, out int end)
    {
        end = start;

        while (end < data.Length)
        {
            var rest = data[end..];

            if (rest.Length < sizeof(int) || BinaryPrimitives.ReadInt32LittleEndian(rest) == 0)
                return rest.IndexOfAnyExcept((byte)0) < 0 ? null : "invalid record padding";

            int index = BinaryPrimitives.ReadInt32LittleEndian(rest);

            if (rest.Length < 2 * sizeof(int) || !allowed.Contains(index))
                return $"invalid component header or index {index}";

            int length = BinaryPrimitives.ReadInt32LittleEndian(rest[sizeof(int)..]);
            var payload = rest[(2 * sizeof(int))..];

            if ((uint)length > (uint)payload.Length || !writers[index].CanRead(payload[..length]))
                return $"invalid payload for component {index}";

            end += 2 * sizeof(int) + length;
        }

        return null;
    }

    public void Read(EntMutIdx ent, ReadOnlySpan<byte> data, int offset, bool trackLocations)
    {
        while (offset < data.Length)
        {
            int index = BinaryPrimitives.ReadInt32LittleEndian(data[offset..]);
            int length = BinaryPrimitives.ReadInt32LittleEndian(data[(offset + sizeof(int))..]);
            offset += 2 * sizeof(int);
            var writer = writers[index];
            writer.Read(ent, data.Slice(offset, length));

            if (trackLocations)
                writer.WritePloc(ent, new(offset, length));

            offset += length;
        }
    }
}
