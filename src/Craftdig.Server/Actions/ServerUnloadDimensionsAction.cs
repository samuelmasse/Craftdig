namespace Craftdig;

[Server]
public class ServerUnloadDimensionsAction(WorldDimensions dimensions, ServerSockets sockets, ServerPlayerRequests players)
{
    public void Run()
    {
        players.Tick(sockets.BeginTick());
        dimensions.Unload(loader => loader.Get<DimensionServerUnloader>().Run());
        sockets.ReleaseCompleted();
    }
}
