namespace Craftdig;

[ServerLoader]
public class ServerLoader(
    ServerLoadDimensionsAction loadDimensions,
    ServerRegisterHandlersAction registerHandlers,
    ServerShutdownHandlers shutdownHandlers,
    ServerTickTimer tickTimer,
    ServerTicks ticks,
    ServerPresenceLoop presence,
    ServerListener listener,
    ServerListenerTls listenerTls)
{
    public void Run()
    {
        loadDimensions.Run();
        registerHandlers.Run();
        presence.Start();
        listener.Start();
        listenerTls.Start();
        tickTimer.Start();
        ticks.Start();
        shutdownHandlers.Register();
    }
}
