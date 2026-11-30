namespace Craftdig;

public class EntCompressor(WorldModuleIndices moduleIndices, int size)
{
    private readonly ChunkUpdateBlockEntry[] buffer = new ChunkUpdateBlockEntry[size];
    private readonly byte[] data = new byte[BrotliEncoder.GetMaxCompressedLength(size * ChunkUpdateBlockEntry.Size)];

    public bool TryCompress(ReadOnlySpan<Ent> blocks, out ReadOnlySpan<byte> compressed)
    {
        int count = 0;
        AppendRuns(blocks, ref count);
        return TryFinish(count, out compressed);
    }

    public bool TryCompress(ChunkBlocks blocks, out ReadOnlySpan<byte> compressed)
    {
        int count = 0;

        for (int sz = 0; sz < SectionHeight; sz++)
        {
            var section = blocks.ReadSection(sz, out var uniform);

            if (section.IsEmpty)
                buffer[count++] = new() { Value = moduleIndices[uniform], Count = SectionVolume };
            else AppendRuns(section, ref count);
        }

        return TryFinish(count, out compressed);
    }

    private void AppendRuns(ReadOnlySpan<Ent> blocks, ref int count)
    {
        if (blocks.IsEmpty)
            return;

        Ent previous = blocks[0];
        int run = 1;

        for (int i = 1; i < blocks.Length; i++)
        {
            var block = blocks[i];

            if (block == previous)
            {
                run++;
                continue;
            }

            buffer[count++] = new() { Value = moduleIndices[previous], Count = run };
            previous = block;
            run = 1;
        }

        buffer[count++] = new() { Value = moduleIndices[previous], Count = run };
    }

    private bool TryFinish(int count, out ReadOnlySpan<byte> compressed)
    {
        if (!BrotliEncoder.TryCompress(MemoryMarshal.AsBytes(buffer.AsSpan(0, count)), data, out int compressedBytes))
        {
            compressed = default;
            return false;
        }

        compressed = data.AsSpan(0, compressedBytes);
        return true;
    }
}
