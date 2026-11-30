namespace Craftdig;

[Module]
public class ModuleMultiplayerConnectAction
{
    private readonly Log log;
    private readonly AppClientOptions clientOptions;
    private readonly ModuleClientTls clientTls;
    private readonly ModuleMultiplayerAuthenticator authenticator;
    private readonly Lock gate = new();
    private ConnectState state;

    public ModuleMultiplayerConnectAction(
        Log log,
        ModuleMenuUnload unload,
        AppClientOptions clientOptions,
        ModuleClientTls clientTls,
        ModuleMultiplayerAuthenticator authenticator)
    {
        this.log = log;
        this.clientOptions = clientOptions;
        this.clientTls = clientTls;
        this.authenticator = authenticator;
        unload.Add(Cancel);
    }

    public ServerAddress? Address
    {
        get { lock (gate) return state.Address; }
    }

    public bool Connecting
    {
        get { lock (gate) return state.Thread != null; }
    }

    public Exception? Exception
    {
        get { lock (gate) return state.Exception; }
    }

    public void Start(ServerAddress address)
    {
        log.Info("Starting multiplayer connection to {0}:{1}", address.Host, address.Port);
        Cancel();

        var cancel = new CancellationTokenSource();
        var worker = new Thread(() => Connect(address, cancel))
        {
            IsBackground = true,
            Name = "Craftdig multiplayer connect",
        };

        lock (gate)
        {
            state.Address = address;
            state.Exception = null;
            state.Cancellation = cancel;
            state.Thread = worker;
        }

        worker.Start();
    }

    public void Cancel()
    {
        CancellationTokenSource? cancel;
        WorldSocket? socket;
        TcpClient? tcp;
        Thread? worker;

        lock (gate)
        {
            cancel = state.Cancellation;
            socket = state.Pending.Socket;
            tcp = state.Pending.Tcp;
            worker = state.Thread;
        }

        cancel?.Cancel();
        socket?.Disconnect();
        tcp?.Dispose();
        worker?.Join();

        lock (gate)
        {
            ClearUnclaimedConnectionLocked();
            state.Cancellation?.Dispose();
            state.Cancellation = null;
        }
    }

    public bool TryTakeConnection(
        [NotNullWhen(true)] out WorldSocket? connectedSocket,
        [NotNullWhen(true)] out WorldIdentitySession? connectedIdentity)
    {
        lock (gate)
        {
            if (state.Thread != null || state.Exception != null ||
                state.Pending.Socket == null || state.Pending.Identity == null)
            {
                connectedSocket = null;
                connectedIdentity = null;
                return false;
            }

            connectedSocket = state.Pending.Socket;
            connectedIdentity = state.Pending.Identity;
            state.Pending = default;
            state.Cancellation?.Dispose();
            state.Cancellation = null;
            return true;
        }
    }

    private void Connect(ServerAddress target, CancellationTokenSource cancel)
    {
        Exception? failure = null;

        try
        {
            var (socket, identity) = EstablishConnection(target, cancel.Token);
            authenticator.Authenticate(socket, identity, cancel.Token);
        }
        catch (Exception e)
        {
            log.Warn("Multiplayer connection failed during setup or authentication with {0}", e.GetType().Name);
            failure = e;
        }

        bool failed = failure != null || cancel.IsCancellationRequested;

        if (failed)
        {
            WorldSocket? socket;

            lock (gate)
                socket = state.Pending.Socket;

            socket?.Disconnect();
            authenticator.Stop();
        }

        lock (gate)
        {
            state.Exception = failure;

            if (failed)
                ClearUnclaimedConnectionLocked();

            state.Thread = null;
        }
    }

    private (WorldSocket Socket, WorldIdentitySession Identity) EstablishConnection(
        ServerAddress target,
        CancellationToken token)
    {
        var tcp = new TcpClient { NoDelay = true };

        lock (gate)
        {
            token.ThrowIfCancellationRequested();
            state.Pending.Tcp = tcp;
        }

        tcp.ConnectAsync(target.Host, target.Port, token).GetAwaiter().GetResult();
        var (stream, identity) = OpenTransport(tcp, target);
        var socket = new WorldSocket(log, tcp, stream);

        lock (gate)
        {
            state.Pending.Stream = stream;
            state.Pending.Identity = identity;
            state.Pending.Socket = socket;
        }

        return (socket, identity);
    }

    private (Stream Stream, WorldIdentitySession Identity) OpenTransport(TcpClient tcp, ServerAddress target)
    {
        if (clientOptions.UseRawTcp)
        {
            log.Warn("Using raw TCP development transport; server identity and player Identity are unverified");

            if (clientOptions.NoAuthUser == null)
            {
                log.Warn("Rejecting raw TCP connection because no development no-auth username is configured");
                throw new InvalidOperationException("Raw TCP is unverified and requires a development no-auth username.");
            }

            return (tcp.GetStream(), WorldIdentitySession.CreateUnverified());
        }

        var stream = clientTls.Connect(tcp, target.Host);

        if (!ServerContext.TryCreate(target.Host, target.Port, out var serverContext))
        {
            stream.Dispose();
            log.Warn("Rejecting multiplayer address because its server context is not canonical");
            throw new InvalidDataException("The selected multiplayer server address is not canonicalizable.");
        }

        if (clientOptions.NoAuthUser != null)
        {
            log.Warn("Using TLS development no-auth mode; player Identity is unverified");
            return (stream, WorldIdentitySession.CreateUnverified(serverContext));
        }

        return (stream, WorldIdentitySession.CreateAuthenticated(serverContext));
    }

    private void ClearUnclaimedConnectionLocked()
    {
        state.Pending.Socket?.Disconnect();
        state.Pending.Socket?.ReleaseState();
        state.Pending.Stream?.Dispose();
        state.Pending.Tcp?.Dispose();
        state.Pending.Identity?.Dispose();
        state.Pending = default;
    }

    private struct ConnectState
    {
        public ServerAddress? Address;
        public Thread? Thread;
        public PendingConnection Pending;
        public CancellationTokenSource? Cancellation;
        public Exception? Exception;
    }

    private struct PendingConnection
    {
        public TcpClient? Tcp;
        public Stream? Stream;
        public WorldSocket? Socket;
        public WorldIdentitySession? Identity;
    }
}
