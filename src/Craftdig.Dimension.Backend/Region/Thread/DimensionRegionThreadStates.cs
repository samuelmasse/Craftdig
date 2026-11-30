namespace Craftdig;

[Dimension]
public class DimensionRegionThreadStates(
    Log log,
    DimensionPaths paths,
    DimensionRegionThreadBuckets buckets,
    DimensionRegionThreadFileHandles fileHandles)
{
    private readonly Dictionary<Vec2i, RegionState> dict = [];
    private readonly Dictionary<Vec2i, long> access = [];
    private readonly List<Vec2i> remove = [];
    private readonly List<string> flush = [];
    private readonly byte[] indexBuffer = new byte[RegionIndex.FileSize];

    public RegionState this[Vec2i rloc]
    {
        get
        {
            if (!dict.TryGetValue(rloc, out var state))
            {
                state = New(rloc);
                dict.Add(rloc, state);
            }

            access[rloc] = Stopwatch.GetTimestamp();
            return state;
        }
    }

    public void Drain()
    {
        if (dict.Count < 8)
            return;

        foreach (var (rloc, time) in access)
        {
            if (Stopwatch.GetElapsedTime(time).TotalSeconds > 5)
                remove.Add(rloc);
        }

        foreach (var rloc in remove)
        {
            var state = dict[rloc];

            foreach (var item in state.Files.Buckets)
                flush.Add(item);

            access.Remove(rloc);
            dict.Remove(rloc);
        }

        remove.Clear();

        if (flush.Count == 0)
            return;

        fileHandles.Drain(CollectionsMarshal.AsSpan(flush));
        flush.Clear();
    }

    private RegionState New(Vec2i rloc)
    {
        var state = new RegionState(paths.Regions, rloc, buckets.Count);

        if (!File.Exists(state.Files.Index))
        {
            string directory = Path.GetDirectoryName(state.Files.Index)!;

            if (HasBucketFiles(directory))
                log.Warn("Missing region index {0}: regenerating terrain as chunks load", state.Files.Index);

            return state;
        }

        using var stream = File.OpenRead(state.Files.Index);
        int length = stream.ReadAtLeast(indexBuffer, indexBuffer.Length, false);

        if (stream.Length != indexBuffer.Length || length != indexBuffer.Length)
        {
            log.Warn(
                "Keeping complete entries in {0}: index length {1}, expected {2}",
                state.Files.Index,
                stream.Length,
                indexBuffer.Length);
        }

        state.Index.Read(indexBuffer.AsSpan(0, length));

        for (int i = 0; i < state.Index.Entries.Length; i++)
        {
            ref var entry = ref state.Index.Entries[i];

            if (entry.Bucket == 0 || entry.Bucket >= buckets.Count)
                continue;

            bool validLength = entry.Count > 0 && entry.Count <= buckets.Sizes[entry.Bucket];

            if (!validLength || !state.FreeMap.TryTake(entry.Bucket, entry.Offset))
                entry.Bucket = byte.MaxValue;
        }

        return state;
    }

    private bool HasBucketFiles(string directory)
    {
        if (!Directory.Exists(directory))
            return false;

        foreach (string _ in Directory.EnumerateFiles(directory, "Bucket*.crhb"))
            return true;

        return false;
    }
}
