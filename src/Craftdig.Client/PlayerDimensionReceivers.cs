namespace Craftdig;

[Player]
public class PlayerDimensionReceivers(
    WorldNetLoop loop,
    PlayerPositionUpdateReceiver positionUpdateReceiver,
    PlayerSectionUpdateReceiver sectionUpdateReceiver,
    PlayerChunkUpdateReceiver chunkUpdateReceiver,
    PlayerChunkLightUpdateReceiver chunkLightUpdateReceiver,
    PlayerEntUpdateReceiver entUpdateReceiver,
    PlayerInventoryClient inventory,
    PlayerSlowTickReceiver slowTickReceiver)
{
    public void Bind()
    {
        loop.Register<PositionUpdateCommand>(positionUpdateReceiver.Receive);
        loop.Register<ChunkUpdateCommand, byte>(chunkUpdateReceiver.Receive);
        loop.Register<ChunkLightUpdateCommand, byte>(chunkLightUpdateReceiver.Receive);
        loop.Register<SectionUpdateCommand, byte>(sectionUpdateReceiver.Receive);
        loop.Register<EntSyncSchemaCommand>(entUpdateReceiver.Receive);
        loop.Register<EntUpdateCommand, byte>(entUpdateReceiver.Receive);
        loop.Register<InventoryActionResultCommand>(inventory.Receive);
        loop.Register<SlowTickCommand>(slowTickReceiver.Receive);
    }
}
