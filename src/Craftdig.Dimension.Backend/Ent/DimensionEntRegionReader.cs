namespace Craftdig;

[Dimension]
public class DimensionEntRegionReader(
    DimensionEntArena entArena,
    DimensionPlayerIndex players,
    WorldComponentWriters componentWriters,
    WorldEntRegionBuckets entRegionBuckets,
    DimensionEntRegionFileHandles entRegionFileHandles) :
    WorldEntRegionReader(entArena, componentWriters, entRegionBuckets, entRegionFileHandles)
{
    protected override void Loaded(EntPtrIdx allocation)
    {
        if (allocation.IsPlayer)
            players.Track(allocation);
    }
}
