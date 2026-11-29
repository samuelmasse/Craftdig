namespace Craftdig;

[Dimension]
public class DimensionEntRegionReader(
    Log log,
    DimensionEntArena arena,
    DimensionIndexedComponents indexed,
    WorldSavedComponents components,
    WorldEntRegionBuckets buckets,
    DimensionEntRegionFileHandles handles,
    DimensionItemDrops drops) : WorldEntRegionReader(log, arena, indexed, components, buckets, handles)
{
    protected override void OnLoaded(EntPtrIdx ent)
    {
        if (ent.DroppedItem != default)
            drops.Track(ent);
    }
}
