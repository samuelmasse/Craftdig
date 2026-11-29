namespace Craftdig;

[Dimension]
public class DimensionRegionThreadStates(
    Log log,
    DimensionPaths paths,
    DimensionRegionThreadBuckets buckets,
    DimensionRegionThreadFileHandles fileHandles)
{
    private readonly Dictionary<Vec2i, RegionState> dict = [];
    private readonly Dictionary<Vec2i, DateTime> access = [];
    private readonly List<Vec2i> remove = [];
    private readonly List<string> flush = [];

    public RegionState this[Vec2i rloc]
    {
        get
        {
            if (!dict.TryGetValue(rloc, out var state))
            {
                state = New(rloc);
                dict.Add(rloc, state);
            }

            access[rloc] = DateTime.UtcNow;

            return state;
        }
    }

    public void Drain()
    {
        if (dict.Count < 8)
            return;

        var now = DateTime.UtcNow;

        foreach (var (rloc, time) in access)
        {
            if ((now - time).TotalSeconds > 5)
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
            if (Directory.Exists(directory) && Directory.EnumerateFiles(directory, "Bucket*.crhb").Any())
                log.Warn("Missing region index {0}: regenerating terrain as chunks load", state.Files.Index);

            return state;
        }

        using var stream = File.OpenRead(state.Files.Index);
        var bytes = state.Index.Bytes;
        int length = stream.ReadAtLeast(bytes, bytes.Length, false);

        if (stream.Length != bytes.Length || length != bytes.Length)
        {
            log.Warn("Keeping complete entries in {0}: index length {1}, expected {2}", state.Files.Index, stream.Length, bytes.Length);
            bytes[(length - length % RegionIndexEntry.Size)..].Clear();
        }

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
}
