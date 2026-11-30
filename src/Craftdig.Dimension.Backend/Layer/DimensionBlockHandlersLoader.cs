namespace Craftdig;

[DimensionLoader]
public class DimensionBlockHandlersLoader(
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
            stations.Track(ent);
    }
}
