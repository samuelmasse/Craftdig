namespace Craftdig;

[Dimension]
public class DimensionRegionCheckpoints(
    ModuleSaveFiles files,
    DimensionRegionThreadBuckets buckets,
    DimensionRegionThreadFileHandles fileHandles)
{
    private readonly HashSet<RegionState> modified = [];
    private readonly byte[] indexBuffer = new byte[RegionIndex.FileSize];

    public void RecordWrite(RegionState state, int index, RegionIndexEntry previous, byte bucket)
    {
        // The first replaced slot belongs to the published index until commit. Later edits can reuse unpublished slots.
        if (!state.Replaced.TryAdd(index, previous))
            state.FreeMap.Free(previous.Bucket, previous.Offset);

        state.DirtyBuckets.Add(bucket);
        modified.Add(state);
    }

    public void Commit()
    {
        foreach (var state in modified)
        {
            foreach (byte bucket in state.DirtyBuckets)
                RandomAccess.FlushToDisk(fileHandles[state.Files.Buckets[bucket]]);

            state.Index.Write(indexBuffer);
            files.Replace(state.Files.Index, indexBuffer);

            foreach (var previous in state.Replaced.Values)
            {
                if (previous.Bucket > 0 && previous.Bucket < buckets.Count)
                    state.FreeMap.Free(previous.Bucket, previous.Offset);
            }

            state.Replaced.Clear();
            state.DirtyBuckets.Clear();
        }

        modified.Clear();
    }
}
