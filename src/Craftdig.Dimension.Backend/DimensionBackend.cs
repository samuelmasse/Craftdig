namespace Craftdig;

[Dimension]
public class DimensionBackend(
    DimensionEntStorage entStorage,
    DimensionChunkBackend chunkBackend,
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
        entStorage.Frame();
        chunkBackend.Frame();
    }
}
