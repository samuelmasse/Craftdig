namespace Craftdig;

[Dimension]
public class DimensionBackend(
    DimensionEntPersister entPersister,
    DimensionChunkRequester chunkRequester,
    DimensionChunkReceiver chunkReceiver,
    DimensionRegionReceiver regionReceiver,
    DimensionRegionInvalidation regionInvalidation,
    DimensionConstruction construction,
    DimensionAttachments attachments,
    DimensionLighting lighting,
    DimensionInventoryBackend inventory,
    DimensionFurnaces furnaces,
    DimensionItemDrops itemDrops)
{
    public void Tick()
    {
        attachments.Tick();
        construction.Tick();
        furnaces.Tick();
        inventory.Tick();
        lighting.Tick();
        itemDrops.Collect();
    }

    public void Frame()
    {
        entPersister.Frame();
        regionInvalidation.Frame();
        chunkRequester.Frame();
        chunkReceiver.Frame();
        regionReceiver.Frame();
    }
}
