namespace Craftdig;

[Server]
public class ServerClientLoop(
    Log log,
    ServerNetLoop loop,
    ServerSockets sockets,
    ServerClientThreadPool clientThreadPool,
    ServerClientLimits clientLimits,
    ServerIdentitySessionEvents identitySessionEvents)
{
    private readonly Lock gate = new();
    private long nextSocketId;

    public void Start(NetSocket ns)
    {
        lock (gate)
        {
            var state = ns.ServerState;
            ns.MaxMessageSize = ProtocolLimits.MaxClientMessageSize;
            state.ConnectedTimestamp = Stopwatch.GetTimestamp();
            state.ConnectionGeneration = ++nextSocketId;
            ns.Tag = $"s{state.ConnectionGeneration}";

            var receive = clientThreadPool.Start(execution => Loop(execution, ns));
            var send = clientThreadPool.Start(execution => Push(execution, ns));
            sockets.Add(new(ns, receive, send));
            clientLimits.Pulse();
        }
    }

    private void Loop(ClientThreadExecution execution, NetSocket ns)
    {
        try
        {
            log.Debug("Socket {0} loop running on thread {1}", ns.Tag, execution.ClientThread.Id);
            log.Info("Socket {0} connected : {1}", ns.Tag, ns.Ip);
            loop.Run(ns);
        }
        catch (Exception e)
        {
            if (ns.Connected)
                log.Warn("Socket {0} crashed", ns.Tag, e);
        }
        finally
        {
            ns.Disconnect();
            log.Info("Socket {0} disconnected", ns.Tag);

            identitySessionEvents.PublishDisconnected(ns);
            clientLimits.Pulse();
        }
    }

    private void Push(ClientThreadExecution execution, NetSocket ns)
    {
        try
        {
            log.Debug("Socket {0} push running on thread {1}", ns.Tag, execution.ClientThread.Id);
            ns.Push(default);
        }
        catch (Exception e)
        {
            if (ns.Connected)
                log.Warn("Socket {0} push crashed", ns.Tag, e);
        }
        finally
        {
            ns.Disconnect();
        }
    }
}
