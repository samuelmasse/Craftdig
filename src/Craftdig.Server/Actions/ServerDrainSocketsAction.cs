namespace Craftdig;

[Server]
public class ServerDrainSocketsAction(
    Log log,
    ServerSockets sockets,
    ServerClientThreadPool clientThreadPool,
    ServerClientLimits clientLimits)
{
    public void Run()
    {
        var list = new List<NetSocket>();
        sockets.ForEach(list.Add);

        foreach (var ns in list)
            ns.Disconnect();

        clientThreadPool.StopAndJoin();
        clientLimits.Dispose();

        log.Info("Sockets drained");
    }
}
