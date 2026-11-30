namespace Craftdig;

[Dimension]
public class DimensionRegionThreadStates(
    Log log,
    DimensionPaths paths,
    DimensionRegionThreadBuckets buckets,
    DimensionRegionThreadFileHandles fileHandles)
{
    private CacheState cache = new()
    {
        Regions = [],
        Access = [],
        Remove = [],
        Flush = [],
        IndexBuffer = new byte[RegionIndex.FileSize],
    };

    public RegionState this[Vec2i rloc]
    {
        get
        {
            if (!cache.Regions.TryGetValue(rloc, out var state))
            {
                state = New(rloc);
                cache.Regions.Add(rloc, state);
            }

            cache.Access[rloc] = Stopwatch.GetTimestamp();
            return state;
        }
    }

    public void Drain()
    {
        if (cache.Regions.Count < 8)
            return;

        foreach (var (rloc, time) in cache.Access)
        {
            if (Stopwatch.GetElapsedTime(time).TotalSeconds > 5)
                cache.Remove.Add(rloc);
        }

        foreach (var rloc in cache.Remove)
        {
            var state = cache.Regions[rloc];

            foreach (var item in state.Files.Buckets)
                cache.Flush.Add(item);

            cache.Access.Remove(rloc);
            cache.Regions.Remove(rloc);
        }

        cache.Remove.Clear();

        if (cache.Flush.Count == 0)
            return;

        fileHandles.Drain(CollectionsMarshal.AsSpan(cache.Flush));
        cache.Flush.Clear();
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
        int length = stream.ReadAtLeast(cache.IndexBuffer, cache.IndexBuffer.Length, false);

        if (stream.Length != cache.IndexBuffer.Length || length != cache.IndexBuffer.Length)
        {
            log.Warn(
                "Keeping complete entries in {0}: index length {1}, expected {2}",
                state.Files.Index,
                stream.Length,
                cache.IndexBuffer.Length);
        }

        state.Index.Read(cache.IndexBuffer.AsSpan(0, length));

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

    private static bool HasBucketFiles(string directory)
    {
        if (!Directory.Exists(directory))
            return false;

        foreach (string _ in Directory.EnumerateFiles(directory, "Bucket*.crhb"))
            return true;

        return false;
    }

    private struct CacheState
    {
        public Dictionary<Vec2i, RegionState> Regions;
        public Dictionary<Vec2i, long> Access;
        public List<Vec2i> Remove;
        public List<string> Flush;
        public byte[] IndexBuffer;
    }
}
