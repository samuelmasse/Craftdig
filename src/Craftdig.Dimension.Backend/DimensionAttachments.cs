namespace Craftdig;

[Dimension]
public class DimensionAttachments(
    DimensionEnt dimension,
    DimensionBlocks blocks,
    DimensionBlocksRaw raw,
    DimensionItemDrops drops)
{
    private const int MountDirectionCount = 5;

    private readonly List<Vec2i> arrivals = [];

    public void BlockChanged(Vec3i support, Ent previous, Ent current)
    {
        if (!previous.SupportsAttachments || current.SupportsAttachments)
            return;

        DetachFrom(support, drop: true);
    }

    public void ClearAttached(Vec3i support) => DetachFrom(support, drop: false);

    public void ChunkLoaded(EntMutIdx chunk) => arrivals.Add(chunk.Cloc);

    public void Tick()
    {
        foreach (var cloc in arrivals)
        {
            if (!raw.TryGetChunkBlocks(cloc, out var chunk))
                continue;

            // Check mounts restored inside this chunk, then the neighboring faces that can now see their support.
            Check(cloc, chunk, Vec2i.Zero);

            for (int i = 1; i < MountDirectionCount; i++)
            {
                var normal = MountNormal(i).Xy;
                var neighbor = cloc + normal;

                if (raw.TryGetChunkBlocks(neighbor, out var adjacent))
                    Check(neighbor, adjacent, normal);
            }
        }

        arrivals.Clear();
    }

    private void DetachFrom(Vec3i support, bool drop)
    {
        for (int i = 0; i < MountDirectionCount; i++)
        {
            var normal = MountNormal(i);
            var loc = support + normal;

            if (blocks.TryGet(loc, out var block) && block.TorchMount?.Normal == normal)
                Detach(loc, block, drop);
        }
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
                            Detach(loc, block, drop: true);
                    }
                }
            }
        }
    }

    private void Detach(Vec3i loc, Ent block, bool drop)
    {
        if (blocks.TrySet(loc, dimension.Air) && drop && block.BreakDrop != default)
            drops.Spawn(new(block.BreakDrop, 1), loc);
    }

    private static Vec3i MountNormal(int index) => index switch
    {
        0 => (0, 0, 1),
        1 => (1, 0, 0),
        2 => (-1, 0, 0),
        3 => (0, 1, 0),
        _ => (0, -1, 0),
    };
}
