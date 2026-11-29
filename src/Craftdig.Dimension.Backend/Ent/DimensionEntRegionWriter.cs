namespace Craftdig;

[Dimension]
public class DimensionEntRegionWriter(
    DimensionPlayerRecords players,
    DimensionIndexedComponents indexedComponents,
    WorldComponentWriters componentWriters,
    WorldSavedComponents components,
    WorldEntRegionBuckets entRegionBuckets,
    DimensionEntRegionFileHandles entRegionFileHandles,
    DimensionEntRegionStates entRegionStates) :
    WorldEntRegionWriter(indexedComponents, componentWriters, components, entRegionBuckets, entRegionFileHandles, entRegionStates)
{
    public override void Write(EntMutIdx ent)
    {
        if (ent.IsPlayer)
            players.Schedule(ent);
        else base.Write(ent);
    }

    protected override Vec2i Rloc(EntMutIdx ent) => ent.Position.ToLoc().Xy.ToCloc().ToRloc();
}
