namespace Craftdig;

[ServerLoader]
public class ServerUnloader(
    Log log,
    ServerShutdownHandlers shutdownHandlers,
    ServerTickTimer tickTimer,
    ServerListener listener,
    ServerListenerTls listenerTls,
    ServerDrainSocketsAction drainSockets,
    ServerPresenceLoop presence,
    ServerUnloadDimensionsAction unloadDimensions)
{
    public void Run()
    {
        tickTimer.Stop();
        listener.Join();
        listenerTls.Join();
        drainSockets.Run();
        presence.Stop();
        presence.Join();

        unloadDimensions.Run();
        shutdownHandlers.Unregister();
        log.Info("Server unloaded");
    }
}
