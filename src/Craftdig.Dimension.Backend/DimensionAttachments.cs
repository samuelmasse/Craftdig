namespace Craftdig;

[Dimension]
public class DimensionAttachments(
    DimensionEnt dimension,
    DimensionBlocks blocks,
    DimensionBlocksRaw raw,
    DimensionItemDrops drops)
{
    private const int MountDirectionCount = 6;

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
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                    CheckIfSurrounded(cloc + (dx, dy));
            }
        }

        arrivals.Clear();
    }

    private void CheckIfSurrounded(Vec2i cloc)
    {
        if (!raw.TryGetChunkBlocks(cloc, out var chunk) || chunk.AttachmentSections == 0)
            return;

        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                if ((dx != 0 || dy != 0) && !raw.TryGetChunkBlocks(cloc + (dx, dy), out _))
                    return;
            }
        }

        Check(cloc, chunk);
    }

    private void DetachFrom(Vec3i support, bool drop)
    {
        for (int i = 0; i < MountDirectionCount; i++)
        {
            var normal = MountNormal(i);
            var loc = support + normal;

            if (blocks.TryGet(loc, out var block) && block.Attachment?.Normal == normal)
                Detach(loc, block, drop);
        }
    }

    private void Check(Vec2i cloc, ChunkBlocks chunk)
    {
        var origin = cloc * SectionSize;

        for (uint sections = chunk.AttachmentSections; sections != 0; sections &= sections - 1)
        {
            int start = BitOperations.TrailingZeroCount(sections) * SectionSize;

            for (int z = start; z < start + SectionSize; z++)
            {
                for (int y = 0; y < SectionSize; y++)
                {
                    for (int x = 0; x < SectionSize; x++)
                    {
                        var block = chunk[(x, y, z)];

                        if (block.Attachment is not { } attachment)
                            continue;

                        var loc = new Vec3i(origin + (x, y), z);

                        if (blocks.TryGet(loc - attachment.Normal, out var support) && !support.SupportsAttachments)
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

    private Vec3i MountNormal(int index) => index switch
    {
        0 => (0, 0, 1),
        1 => (0, 0, -1),
        2 => (1, 0, 0),
        3 => (-1, 0, 0),
        4 => (0, 1, 0),
        _ => (0, -1, 0),
    };
}
