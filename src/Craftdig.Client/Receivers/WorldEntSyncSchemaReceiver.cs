namespace Craftdig;

[World]
public class WorldEntSyncSchemaReceiver(
    WorldEntSyncCatalog worldCatalog,
    DimensionEntSyncCatalog dimensionCatalog,
    WorldSocket socket)
{
    public void Receive(EntSyncSchemaCommand command)
    {
        if (command.WorldSchema != worldCatalog.SchemaHash ||
            command.DimensionSchema != dimensionCatalog.SchemaHash)
            socket.Disconnect();
    }
}
