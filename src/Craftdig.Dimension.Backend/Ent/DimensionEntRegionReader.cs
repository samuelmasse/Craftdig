namespace Craftdig;

[Dimension]
public class DimensionEntRegionReader(
    Log log,
    DimensionEntArena arena,
    DimensionIndexedComponents indexed,
    WorldSavedComponents components,
    WorldEntRegionBuckets buckets,
    DimensionEntRegionFileHandles handles) : WorldEntRegionReader(log, arena, indexed, components, buckets, handles);
