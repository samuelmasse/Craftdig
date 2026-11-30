namespace Craftdig;

[Dimension]
public class DimensionRegionThreadReader(
    WorldModuleIndices moduleIndices,
    DimensionRegionThreadFileHandles handles,
    DimensionRegionThreadBuckets buckets)
{
    private readonly RegionBlockEntry[] buffer = new RegionBlockEntry[SectionVolume];
    private readonly byte[] compressed = new byte[BrotliEncoder.GetMaxCompressedLength(SectionVolume * RegionBlockEntry.Size)];

    public string? Read(RegionState state, RegionIndexEntry entry, ChunkBlocks blocks, int sz)
    {
        if (entry.Bucket == 0)
            return "missing section index";

        if (entry.Bucket >= buckets.Count)
            return "invalid or overlapping section allocation";

        if (entry.Offset < 0)
            return "invalid section offset";

        int slotSize = buckets.Sizes[entry.Bucket];

        if (entry.Count <= 0 || entry.Count > slotSize || entry.Count > compressed.Length)
            return "invalid compressed length";

        var handle = handles[state.Files.Buckets[entry.Bucket]];
        var source = compressed.AsSpan(0, entry.Count);

        if (RandomAccess.Read(handle, source, (long)entry.Offset * slotSize) != source.Length)
            return "bucket ends before the indexed payload";

        using var decoder = new BrotliDecoder();
        var status = decoder.Decompress(source, MemoryMarshal.AsBytes(buffer.AsSpan()), out int consumed, out int bytes);

        if (status != OperationStatus.Done || consumed != source.Length || bytes % RegionBlockEntry.Size != 0)
            return "invalid compressed section";

        var runs = buffer.AsSpan(0, bytes / RegionBlockEntry.Size);
        int remaining = SectionVolume;

        foreach (var run in runs)
        {
            if (run.Count <= 0 || run.Count > remaining)
                return "invalid block run length";

            if (!moduleIndices.Contains(run.Value) || !moduleIndices[run.Value].IsBlock)
                return "unknown block ID";

            remaining -= run.Count;
        }

        if (remaining != 0)
            return "incomplete block runs";

        Decode(blocks, sz, runs);
        return null;
    }

    private void Decode(ChunkBlocks blocks, int sz, ReadOnlySpan<RegionBlockEntry> runs)
    {
        if (runs.Length == 1)
        {
            blocks.Fill(sz, moduleIndices[runs[0].Value]);
            return;
        }

        var section = blocks.Slice(sz);

        foreach (var run in runs)
        {
            var block = moduleIndices[run.Value];

            if (block.TorchMount != null)
                blocks.MarkAttachmentSection(sz);

            section[..run.Count].Fill(block);
            section = section[run.Count..];
        }
    }
}
