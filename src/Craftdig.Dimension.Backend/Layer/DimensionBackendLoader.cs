namespace Craftdig;

[DimensionLoader]
public class DimensionBackendLoader(
    DimensionEntIdxContext context,
    DimensionPlayerIndex playerIndex,
    DimensionEntStorage entStorage,
    DimensionChunkBackend chunkBackend,
    DimensionBlockHandlersLoader blockHandlers,
    DimensionChunkEntHandlersLoader chunkEntHandlers)
{
    public void Run()
    {
        entStorage.Register(context);
        context.OnDisposing(playerIndex.Untrack);
        context.AddIndex(playerIndex.Remove)
            .OnChange<Guid, WorldComponents.Id>(playerIndex.UpdateId)
            .OnChange<bool, DimensionComponents.IsPlayer>(playerIndex.UpdatePlayer);
        blockHandlers.Run();
        chunkEntHandlers.Run();

        entStorage.Start();
        chunkBackend.Start();
    }
}
