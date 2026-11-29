namespace Craftdig;

[World]
public class WorldEntRegionReader(
    Log log,
    WorldEntArena arena,
    WorldIndexedComponents indexed,
    WorldSavedComponents components,
    WorldEntRegionBuckets buckets,
    WorldEntRegionFileHandles handles)
{
    private readonly ArrayBufferWriter<byte> buffer = new();

    public void ReadEntsFromRegion(EntRegionState region)
    {
        for (int i = 0; i < region.Files.Buckets.Length; i++)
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
        var handle = handles[path];
        long length = RandomAccess.GetLength(handle);
        var span = buffer.GetSpan(1024 * 1024);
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
        Loaded(ent);
        ent.Ploc = new(region.Rloc, (byte)bucket, slot, size);
        ent.IsLoading = false;
        region.FreeMap.Take(bucket, slot);
        region.Ents.Add(ent);
    }

    protected virtual void Loaded(EntPtrIdx allocation) { }
}
