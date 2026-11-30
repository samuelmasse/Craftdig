namespace Craftdig;

[Player]
public class PlayerSectionUpdateReceiver(
    WorldModuleIndices moduleIndices,
    PlayerSectionUpdateQueue sectionUpdateQueue)
{
    private readonly EntDecompressor decompressor = new(moduleIndices);
    private readonly ConcurrentBag<Ent[]> pool = [];

    public void Receive(SectionUpdateCommand cmd, ReadOnlySpan<byte> data)
    {
        if (!pool.TryTake(out var section))
            section = new Ent[SectionVolume];

        if (!decompressor.TryDecompress(data, section))
        {
            pool.Add(section);
            throw new InvalidDataException($"Section update for {cmd.Sloc} has invalid compressed block data.");
        }

        sectionUpdateQueue.Enqueue((cmd.Sloc, section));
    }

    public void Return(Ent[] arr) => pool.Add(arr);
}
