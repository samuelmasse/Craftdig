namespace Craftdig;

public class ServerPingTask(ServerAddress address)
{
    private readonly Lock gate = new();
    private readonly CancellationTokenSource token = new();
    private readonly TcpClient tcp = new() { NoDelay = true };
    private NetSocket? socket;
    private ServerPingResult? result;
    private bool disposed;

    public ServerAddress Address => address;
    public CancellationToken Cancellation => token.Token;
    public TcpClient Tcp => tcp;

    public ServerPingResult? Result
    {
        get => Volatile.Read(ref result);
        set => Volatile.Write(ref result, value);
    }

    public void AttachSocket(NetSocket value)
    {
        bool canceled;

        lock (gate)
        {
            socket = value;
            canceled = token.IsCancellationRequested || disposed;
        }

        if (canceled)
            value.Disconnect();
    }

    public void Cancel()
    {
        NetSocket? active;

        lock (gate)
        {
            if (disposed)
                return;

            token.Cancel();
            active = socket;
        }

        active?.Disconnect();
        tcp.Dispose();
    }

    public void Complete()
    {
        NetSocket? active;

        lock (gate)
        {
            if (disposed)
                return;

            disposed = true;
            active = socket;
            socket = null;
        }

        active?.Disconnect();
        active?.ReleaseState();
        tcp.Dispose();
        token.Dispose();
    }
}
