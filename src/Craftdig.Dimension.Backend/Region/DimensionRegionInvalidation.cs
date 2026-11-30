namespace Craftdig;

[Dimension]
public class DimensionRegionInvalidation(
    DimensionBlockChanges blockChanges,
    DimensionBlocksRaw blocksRaw,
    DimensionRegionThreadWorkQueue regionThreadWorkQueue)
{
    private readonly Dictionary<Vec3i, long> dirty = [];
    private readonly HashSet<Vec3i> scheduled = [];

    public void Frame()
    {
        long now = Stopwatch.GetTimestamp();

        foreach (var c in blockChanges.Span)
        {
            var sloc = c.Loc.ToSloc();
            dirty.TryAdd(sloc, now);
        }

        foreach (var d in dirty)
        {
            if (Stopwatch.GetElapsedTime(d.Value).TotalMilliseconds > 100)
                scheduled.Add(d.Key);
        }

        foreach (var sloc in scheduled)
        {
            Write(sloc);
            dirty.Remove(sloc);
        }

        scheduled.Clear();
    }

    public void Drain()
    {
        foreach (var d in dirty)
            Write(d.Key);

        dirty.Clear();
    }

    public void Drain(Vec3i sloc)
    {
        if (dirty.Remove(sloc))
            Write(sloc);
    }

    private void Write(Vec3i sloc)
    {
        if (!blocksRaw.TryGetChunkBlocks(sloc.Xy, out var blocks))
            return;

        regionThreadWorkQueue.WriteSection(sloc, blocks);
    }
}
