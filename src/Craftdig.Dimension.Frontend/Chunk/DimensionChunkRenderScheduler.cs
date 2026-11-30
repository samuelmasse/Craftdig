namespace Craftdig;

[Dimension]
public class DimensionChunkRenderScheduler(DimensionChunks chunks, DimensionBlocksRaw blocksRaw)
{
    public void Add(Vec2i cloc)
    {
        Process(cloc);
        Process(cloc + (1, 0));
        Process(cloc + (0, 1));
        Process(cloc + (-1, 0));
        Process(cloc + (0, -1));
        Process(cloc + (1, 1));
        Process(cloc + (-1, 1));
        Process(cloc + (-1, -1));
        Process(cloc + (1, -1));
    }

    private void Process(Vec2i cloc)
    {
        if (IsUnavailable(cloc + (1, 0)) ||
            IsUnavailable(cloc + (0, 1)) ||
            IsUnavailable(cloc + (-1, 0)) ||
            IsUnavailable(cloc + (0, -1)) ||
            IsUnavailable(cloc + (1, 1)) ||
            IsUnavailable(cloc + (-1, 1)) ||
            IsUnavailable(cloc + (-1, -1)) ||
            IsUnavailable(cloc + (1, -1)))
            return;

        if (!chunks.TryGet(cloc, out var chunk))
            return;

        if (!chunk.IsLightReady)
            return;

        if (!blocksRaw.TryGetChunkBlocks(cloc, out var blocks))
            return;

        if (!chunk.IsUnrenderedListBuilt)
        {
            uint unrendered = chunk.Unrendered;

            for (int sz = 0; sz < SectionHeight; sz++)
            {
                if (ShouldMesh(cloc, blocks, sz))
                    unrendered |= 1u << sz;
            }

            chunk.Unrendered = unrendered;
            chunk.IsUnrenderedListBuilt = true;
        }

        chunk.IsReadyToRender = true;
    }

    private bool ShouldMesh(Vec2i cloc, ChunkBlocks blocks, int sz)
    {
        if (!blocks.TryGetUniform(sz, out var uniform))
            return true;

        if (!uniform.IsSolid)
            return uniform.Attachment != null;

        if (uniform.LightOpacity < LightLevel.Max || sz == 0 || sz == SectionHeight - 1 ||
            !IsUniformOpaque(blocks, sz - 1) ||
            !IsUniformOpaque(blocks, sz + 1))
            return true;

        return !IsUniformOpaque(cloc + (1, 0), sz) ||
               !IsUniformOpaque(cloc + (-1, 0), sz) ||
               !IsUniformOpaque(cloc + (0, 1), sz) ||
               !IsUniformOpaque(cloc + (0, -1), sz);
    }

    private bool IsUniformOpaque(Vec2i cloc, int sz) =>
        blocksRaw.TryGetChunkBlocks(cloc, out var blocks) && IsUniformOpaque(blocks, sz);

    private bool IsUniformOpaque(ChunkBlocks blocks, int sz)
    {
        return blocks.TryGetUniform(sz, out var uniform) && uniform.LightOpacity >= LightLevel.Max;
    }

    private bool IsUnavailable(Vec2i cloc) =>
        !chunks.TryGet(cloc, out var chunk) || !chunk.IsLightReady;
}
