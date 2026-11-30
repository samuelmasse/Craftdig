namespace Craftdig;

[Dimension]
public class DimensionPlayerRecords(
    WorldSavedComponents components,
    WorldModuleIndices modules,
    WorldPlayerFiles files,
    DimensionEnt dimension,
    DimensionIndexedComponents saved)
{
    public void Copy(Ent source, EntMutIdx destination) => components.Copy(source, destination, saved.Indices);
    public void Schedule(EntMutIdx player) => files.Schedule(player.Id, Encode(player));
    public void Commit(EntMutIdx player) => files.Commit(player.Id, Encode(player));

    public string? Validate(byte[] record)
    {
        var data = record.AsSpan(0, record.Length - sizeof(ulong));

        if (components.Validate(data, sizeof(int), saved.Indices, out int end) is { } problem)
            return problem;

        return end == data.Length ? null : "unexpected padding in player record";
    }

    public void Restore(EntMutIdx player, byte[] record)
    {
        player.IsLoading = true;
        components.Read(player, record.AsSpan(0, record.Length - sizeof(ulong)), sizeof(int), false);
        player.IsLoading = false;
    }

    private byte[] Encode(EntMutIdx player)
    {
        int size = components.Measure(player, saved.Indices);
        var bytes = new byte[sizeof(int) + size + sizeof(ulong)];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, modules[dimension]);
        components.Write(player, saved.Indices, bytes, sizeof(int), false);
        return bytes;
    }
}
