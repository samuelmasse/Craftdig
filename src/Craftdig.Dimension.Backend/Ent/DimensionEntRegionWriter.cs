namespace Craftdig;

[Dimension]
public class DimensionEntRegionWriter(
    DimensionIndexedComponents indexedComponents,
    WorldComponentWriters componentWriters,
    WorldSavedComponents components,
    WorldEntRegionBuckets entRegionBuckets,
    DimensionEntRegionFileHandles entRegionFileHandles,
    DimensionEntRegionStates entRegionStates) :
    WorldEntRegionWriter(indexedComponents, componentWriters, components, entRegionBuckets, entRegionFileHandles, entRegionStates)
{
    protected override Vec2i Rloc(EntMutIdx ent) => ent.Position.ToLoc().Xy.ToCloc().ToRloc();
}
