namespace Craftdig;

[Dimension]
public class DimensionRegionWriter(
    WorldModuleIndices moduleIndices,
    DimensionRegionThreadFileHandles regionFileHandles,
    DimensionRegionThreadStates regionStates,
    DimensionRegionCheckpoints checkpoints,
    DimensionRegionThreadBuckets regionBuckets)
{
    private readonly RegionBlockEntry[] buffer = new RegionBlockEntry[SectionVolume];
    private readonly byte[] compressed = new byte[BrotliEncoder.GetMaxCompressedLength(SectionVolume * RegionBlockEntry.Size)];
    private int bytes;

    public void Write(RegionSectionSnapshot section, Vec3i sloc)
    {
        var state = regionStates[sloc.Xy.ToRloc()];
        var offset = sloc - state.Origin;
        ref var alloc = ref state.Index[offset];

        if (section.Blocks is { } blocks)
        {
            EncodeIntoBuffer(blocks.AsSpan(0, SectionVolume));
            ArrayPool<Ent>.Shared.Return(blocks);
        }
        else EncodeIntoBuffer(section.Uniform);

        byte bucket = (byte)regionBuckets.BestFit(bytes);
        checkpoints.RecordWrite(state, state.Index.Index(offset), alloc, bucket);
        int slot = state.FreeMap.Alloc(bucket);
        var handle = regionFileHandles[state.Files.Buckets[bucket]];
        RandomAccess.Write(handle, compressed.AsSpan(0, bytes), (long)slot * regionBuckets.Sizes[bucket]);

        alloc = new() { Bucket = bucket, Offset = slot, Count = bytes };
    }

    private void EncodeIntoBuffer(Ent uniform)
    {
        buffer[0] = new() { Value = moduleIndices[uniform], Count = SectionVolume };
        Compress(1);
    }

    private void EncodeIntoBuffer(ReadOnlySpan<Ent> blocks)
    {
        int count = 0;
        Ent prev = default;
        int run = 0;

        foreach (var block in blocks)
        {
            if (block != prev)
            {
                Flush();
                prev = block;
                run = 1;
            }
            else run++;
        }

        Flush();
        Compress(count);

        void Flush()
        {
            if (run > 0)
                buffer[count++] = new() { Value = moduleIndices[prev], Count = run };
        }
    }

    private void Compress(int count)
    {
        if (!BrotliEncoder.TryCompress(MemoryMarshal.AsBytes(buffer.AsSpan()[..count]), compressed, out bytes))
            throw new InvalidDataException("Failed to compress region section.");
    }
}
