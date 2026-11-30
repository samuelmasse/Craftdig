namespace Craftdig;

public class EntRegionReader(
    Log log,
    WorldEntArena arena,
    SavedComponentSet indexed,
    WorldSavedComponents components,
    BucketLayout buckets,
    TimedRegionFileHandles handles)
{
    private readonly List<Action<EntPtrIdx>> onLoaded = [];
    private readonly ArrayBufferWriter<byte> buffer = new();

    public void OnLoaded(Action<EntPtrIdx> handler) => onLoaded.Add(handler);

    public void ReadEntsFromRegion(EntRegionState region)
    {
        for (int i = 1; i < region.Files.Buckets.Length; i++)
        {
            var path = region.Files.Buckets[i];

            if (!File.Exists(path))
                continue;

            int unit = buckets.Sizes[i];

            if (unit < Unsafe.SizeOf<Guid>())
            {
                log.Warn("Skipping undersized Ent bucket {0}", path);
                continue;
            }

            ReadBucket(region, i, unit, path);
        }
    }

    private void ReadBucket(EntRegionState region, int bucket, int unit, string path)
    {
        var handle = handles.Open(path);
        long length = RandomAccess.GetLength(handle);
        int chunkSize = Math.Max(1024 * 1024, unit);
        var span = buffer.GetSpan(chunkSize)[..chunkSize];
        long offset = 0;

        while (offset < length)
        {
            int count = (int)Math.Min(span.Length, length - offset);
            int read = RandomAccess.Read(handle, span[..count], offset);

            for (int i = 0; i + unit <= read; i += unit)
                ReadSlot(region, bucket, (int)((offset + i) / unit), span.Slice(i, unit));

            if (read != count || read % unit != 0)
            {
                log.Warn("Skipping incomplete Ent slot in {0} at byte {1}", path, offset + read - read % unit);
                return;
            }

            offset += read;
        }
    }

    private void ReadSlot(EntRegionState region, int bucket, int slot, ReadOnlySpan<byte> data)
    {
        var id = MemoryMarshal.Read<Guid>(data);

        if (id == Guid.Empty)
            return;

        if (components.Validate(data, Unsafe.SizeOf<Guid>(), indexed.Indices, out int size) is { } reason)
        {
            log.Warn("Skipping Ent {0} in {1} slot {2}: {3}", id, region.Files.Buckets[bucket], slot, reason);
            return;
        }

        var ent = arena.Alloc(id);
        ent.IsLoading = true;
        components.Read(ent, data[..size], Unsafe.SizeOf<Guid>(), true);
        ent.Ploc = new(region.Rloc, (byte)bucket, slot, size);
        ent.IsLoading = false;
        region.FreeMap.TryTake(bucket, slot);
        region.Ents.Add(ent);

        foreach (var handler in onLoaded)
            handler(ent);
    }
}
