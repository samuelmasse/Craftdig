namespace Craftdig;

[DimensionLoader]
public class DimensionChunkEntHandlersLoader(
    DimensionEntIdxContext context,
    DimensionEntStorage entStorage,
    DimensionItemDrops drops,
    DimensionChunkReceiverHandlers received,
    DimensionChunkUnloaderHandlers unloaded,
    DimensionEntChunkBackendReceiver entReceiver,
    DimensionEntChunkBackendUnloader entUnloader,
    DimensionChunkBackendUnloader chunkUnloader)
{
    public void Run()
    {
        context.OnDisposing(drops.Untrack);
        received.Add(entReceiver.Receive);
        unloaded.Add(chunkUnloader.Unload);
        unloaded.Add(entUnloader.Unload);
        entStorage.OnLoaded(OnEntLoaded);
    }

    private void OnEntLoaded(EntPtrIdx ent)
    {
        if (ent.DroppedItem != default)
            drops.Track(ent);
    }
}
