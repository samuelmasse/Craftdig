namespace Craftdig;

[DimensionLoader]
public class DimensionBlockHandlersLoader(
    DimensionEntIdxContext context,
    DimensionBlocks blocks,
    DimensionLighting lighting,
    DimensionAttachments attachments,
    DimensionStationIndex stations,
    DimensionEntStorage entStorage,
    DimensionChunkReceiverHandlers received,
    DimensionChunkUnloaderHandlers unloaded)
{
    public void Run()
    {
        context.OnDisposing(stations.Untrack);
        context.AddIndex(stations.Remove)
            .OnChange<StationKind, DimensionComponents.StoredStation>(stations.UpdateStation)
            .OnChange<Vec3d, DimensionComponents.Position>(stations.UpdatePosition);
        blocks.Changed += lighting.BlockChanged;
        blocks.Changed += attachments.BlockChanged;
        received.Add(attachments.ChunkLoaded);
        received.Add(stations.LoadChunk);
        unloaded.Add(stations.UnloadChunk);
        entStorage.OnLoaded(OnEntLoaded);
    }

    private void OnEntLoaded(EntPtrIdx ent)
    {
        if (ent.StoredStation != StationKind.None)
            stations.TrackAllocation(ent);
    }
}
