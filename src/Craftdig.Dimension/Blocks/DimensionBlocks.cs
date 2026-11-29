namespace Craftdig;

[Dimension]
public class DimensionBlocks(DimensionBlocksRaw blocksRaw, DimensionBlockChanges blockChanges)
{
    public event Action<Vec3i, Ent, Ent>? Changed;

    public bool TryGet(Vec3i loc, out Ent block)
    {
        return blocksRaw.TryGet(loc, out block);
    }

    public bool TrySet(Vec3i loc, Ent block)
    {
        if (!blocksRaw.TryGet(loc, out var prev) || !blocksRaw.TrySet(loc, block))
            return false;

        if (block != prev)
        {
            blockChanges.Add(loc, prev);
            Changed?.Invoke(loc, prev, block);
        }

        return true;
    }
}
