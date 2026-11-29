namespace Craftdig;

[Server]
public class ServerUnloadDimensionsAction(
    Log log,
    WorldScope worldScope,
    WorldDimensions dimensions,
    ServerSockets sockets,
    ServerPlayerRequests players)
{
    public void Run()
    {
        players.Tick(sockets.BeginTick());

        dimensions.Unload((scope, _) => scope.Get<DimensionPlayerSocketsCleaner>().Tick());

        var worldLoaderScope = worldScope.Scope<WorldLoaderScope>();
        worldLoaderScope.Get<WorldBackendUnloader>().Run();
        worldLoaderScope.Get<WorldUnloader>().Run();
        sockets.ReleaseCompleted();

        log.Info("Dimensions unloaded");
    }
}
