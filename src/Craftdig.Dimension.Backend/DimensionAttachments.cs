namespace Craftdig;

[Dimension]
public class DimensionAttachments(DimensionEnt dimension, DimensionBlocks blocks, DimensionBlocksRaw raw, DimensionItemDrops drops)
{
    private static readonly Vec3i[] normals = [(0, 0, 1), (1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0)];
    private readonly List<Vec2i> arrivals = [];

    public void BlockChanged(Vec3i support, Ent previous, Ent current)
    {
        if (!previous.SupportsAttachments || current.SupportsAttachments)
            return;

        foreach (var normal in normals)
        {
            var loc = support + normal;

            if (blocks.TryGet(loc, out var block) && block.TorchMount?.Normal == normal)
                Detach(loc, block);
        }
    }

    public void ChunkLoaded(EntMutIdx chunk) => arrivals.Add(chunk.Cloc);

    public void Tick()
    {
        foreach (var cloc in arrivals)
        {
            if (!raw.TryGetChunkBlocks(cloc, out var chunk))
                continue;

            // Check mounts restored inside this chunk, then the neighboring faces that can now see their support.
            Check(cloc, chunk, Vec2i.Zero);

            foreach (var normal in normals.AsSpan(1))
            {
                var neighbor = cloc + normal.Xy;

                if (raw.TryGetChunkBlocks(neighbor, out var adjacent))
                    Check(neighbor, adjacent, normal.Xy);
            }
        }

        arrivals.Clear();
    }

    private void Check(Vec2i cloc, ChunkBlocks chunk, Vec2i face)
    {
        var origin = cloc * SectionSize;
        int minX = face.X < 0 ? SectionMask : 0;
        int maxX = face.X > 0 ? 0 : SectionMask;
        int minY = face.Y < 0 ? SectionMask : 0;
        int maxY = face.Y > 0 ? 0 : SectionMask;

        for (uint sections = chunk.AttachmentSections; sections != 0; sections &= sections - 1)
        {
            int start = BitOperations.TrailingZeroCount(sections) * SectionSize;

            for (int z = start; z < start + SectionSize; z++)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        var block = chunk[(x, y, z)];

                        if (block.TorchMount is not { } mount)
                            continue;

                        var loc = new Vec3i(origin + (x, y), z);

                        if (blocks.TryGet(loc - mount.Normal, out var support) && !support.SupportsAttachments)
                            Detach(loc, block);
                    }
                }
            }
        }
    }

    private void Detach(Vec3i loc, Ent block)
    {
        if (blocks.TrySet(loc, dimension.Air))
            drops.Spawn(new(block.BreakDrop, 1), loc);
    }
}
