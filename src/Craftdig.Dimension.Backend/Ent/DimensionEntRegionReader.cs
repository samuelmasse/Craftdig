namespace Craftdig;

[Dimension]
public class DimensionEntRegionReader(
    Log log,
    DimensionEntArena arena,
    DimensionIndexedComponents indexed,
    WorldSavedComponents components,
    WorldEntRegionBuckets buckets,
    DimensionEntRegionFileHandles handles,
    DimensionItemDrops drops,
    DimensionStationIndex stations) : WorldEntRegionReader(log, arena, indexed, components, buckets, handles)
{
    protected override void OnLoaded(EntPtrIdx ent)
    {
        if (ent.DroppedItem != default)
            drops.Track(ent);
        else if (ent.StoredStation != StationKind.None)
            stations.Track(ent);
    }
}
