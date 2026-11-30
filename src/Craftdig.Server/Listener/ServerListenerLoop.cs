namespace Craftdig;

[Server]
public class ServerListenerLoop(Log log, ServerClientLimits clientLimits)
{
    public (Thread, Action) Run(int port, Action<TcpClient, CancellationToken> handler)
    {
        var listener = new TcpListener(IPAddress.Any, port);
        listener.Start(10);
        var state = new ListenerState(listener);

        var thread = new Thread(() => AcceptLoop(port, state, handler));
        return (thread, state.Stop);
    }

    private void AcceptLoop(int port, ListenerState state, Action<TcpClient, CancellationToken> handler)
    {
        try
        {
            while (!state.IsStopped)
                AcceptOne(port, state, handler);
        }
        finally
        {
            state.Dispose();
        }
    }

    private void AcceptOne(int port, ListenerState state, Action<TcpClient, CancellationToken> handler)
    {
        TcpClient? tcp = null;

        try
        {
            clientLimits.Wait();

            if (state.IsStopped)
                return;

            log.Debug("Listener on port {0} accepting new connections", port);
            tcp = state.Listener.AcceptTcpClient();
            log.Debug("Listener on port {0} got a new connection {1}", port, tcp.Client.RemoteEndPoint);
            tcp.NoDelay = true;
            handler(tcp, state.StopToken);
            tcp = null;
        }
        catch (Exception e)
        {
            if (state.IsStopped)
            {
                tcp?.Dispose();
                return;
            }

            if (tcp == null)
                log.Error("Listener on port {0} encountered an error", port, e);
            else log.Error("Listener on port {0} encountered an error with socket {1}", port, tcp.Client.RemoteEndPoint, e);

            tcp?.Dispose();
        }
    }

    private class ListenerState(TcpListener listener)
    {
        private readonly CancellationTokenSource stopCts = new();
        private bool stopped;

        public TcpListener Listener => listener;
        public CancellationToken StopToken => stopCts.Token;
        public bool IsStopped => Volatile.Read(ref stopped);

        public void Stop()
        {
            Volatile.Write(ref stopped, true);
            stopCts.Cancel();
            listener.Dispose();
        }

        public void Dispose() => stopCts.Dispose();
    }
}
