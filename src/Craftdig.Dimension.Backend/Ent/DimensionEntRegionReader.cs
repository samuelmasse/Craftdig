namespace Craftdig;

[Dimension]
public class DimensionEntRegionReader(
    Log log,
    DimensionEntArena arena,
    DimensionPlayerIndex players,
    DimensionIndexedComponents indexed,
    WorldSavedComponents components,
    WorldEntRegionBuckets buckets,
    DimensionEntRegionFileHandles handles) : WorldEntRegionReader(log, arena, indexed, components, buckets, handles)
{
    protected override void Loaded(EntPtrIdx allocation)
    {
        if (allocation.IsPlayer)
            players.Track(allocation);
    }
}
