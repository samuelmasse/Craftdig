namespace Craftdig;

[DimensionLoader]
public class DimensionBackendLoader(
    DimensionChunkCollector collector,
    DimensionEnt dimension,
    DimensionIndexedComponentsMut indexedComponents,
    DimensionEntIdxContext context,
    DimensionPlayerIndex playerIndex,
    DimensionChunkThreads chunkThreads,
    DimensionRegionThread regionThread,
    DimensionEntRegionThread entRegionThread,
    DimensionEntTracker entTracker,
    DimensionEntDisposeTracker entDisposeTracker,
    DimensionBlocks blocks,
    DimensionLighting lighting,
    DimensionChunkReceiverHandlers received,
    DimensionAttachments attachments,
    DimensionItemDrops drops)
{
    public void Run()
    {
        context.OnClearing(entDisposeTracker.Erase);
        context.OnDisposing(entDisposeTracker.Erase);
        context.OnDisposing(drops.Untrack);
        context.AddIndex(playerIndex.Remove)
            .OnChange<Guid, WorldComponents.Id>(playerIndex.UpdateId)
            .OnChange<bool, DimensionComponents.IsPlayer>(playerIndex.UpdatePlayer);
        indexedComponents.AddSaved<DimensionComponents>();

        blocks.Changed += lighting.BlockChanged;
        blocks.Changed += attachments.BlockChanged;
        received.Add(attachments.ChunkLoaded);
        collector.ArrivalChunk = dimension.Arrival.ToLoc().Xy.ToCloc();
        chunkThreads.Start();
        regionThread.Start();
        entRegionThread.Start();
        entTracker.Register();
    }
}
