namespace Craftdig;

public class EntDecompressor(WorldModuleIndices moduleIndices)
{
    private readonly ChunkUpdateBlockEntry[] buffer = new ChunkUpdateBlockEntry[ChunkVolume];

    public bool TryDecompress(ReadOnlySpan<byte> data, Span<Ent> output)
    {
        if (!TryDecodeEntries(data, out var entries))
            return false;

        int cur = 0;

        foreach (var entry in entries)
        {
            if (entry.Count <= 0 || cur + entry.Count > output.Length || !TryResolveBlock(entry.Value, out var block))
                return false;

            output.Slice(cur, entry.Count).Fill(block);
            cur += entry.Count;
        }

        return cur == output.Length;
    }

    public bool TryDecompressChunk(ReadOnlySpan<byte> data, ChunkBlocks blocks)
    {
        if (!TryDecodeEntries(data, out var entries))
            return false;

        int index = 0;

        for (int sz = 0; sz < SectionHeight; sz++)
        {
            if (index >= entries.Length)
                return false;

            var first = entries[index];

            if (first.Count == SectionVolume)
            {
                if (!TryResolveBlock(first.Value, out var uniform))
                    return false;

                blocks.Fill(sz, uniform);
                index++;
                continue;
            }

            var destination = blocks.Slice(sz);
            int offset = 0;

            while (offset < SectionVolume)
            {
                if (index >= entries.Length)
                    return false;

                var entry = entries[index++];

                if (entry.Count <= 0 || offset + entry.Count > SectionVolume || !TryResolveBlock(entry.Value, out var block))
                    return false;

                destination.Slice(offset, entry.Count).Fill(block);
                offset += entry.Count;
            }
        }

        return index == entries.Length;
    }

    private bool TryDecodeEntries(ReadOnlySpan<byte> data, out ReadOnlySpan<ChunkUpdateBlockEntry> entries)
    {
        if (!BrotliDecoder.TryDecompress(data, MemoryMarshal.AsBytes(buffer.AsSpan()), out int bytes) ||
            bytes % ChunkUpdateBlockEntry.Size != 0)
        {
            entries = default;
            return false;
        }

        entries = buffer.AsSpan(0, bytes / ChunkUpdateBlockEntry.Size);
        return true;
    }

    private bool TryResolveBlock(int value, out Ent block)
    {
        if (value == 0)
        {
            block = default;
            return true;
        }

        if (!moduleIndices.Contains(value))
        {
            block = default;
            return false;
        }

        block = moduleIndices[value];
        return block.IsBlock;
    }
}
