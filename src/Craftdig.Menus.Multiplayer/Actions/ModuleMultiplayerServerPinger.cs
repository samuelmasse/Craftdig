namespace Craftdig;

[Module]
public class ModuleMultiplayerServerPinger
{
    private readonly Log log;
    private readonly AppClientOptions clientOptions;
    private readonly ModuleClientTls clientTls;
    private readonly ModuleMultiplayerServerCache serverCache;
    private readonly Dictionary<ServerAddress, ServerPingTask> tasks = [];

    public ModuleMultiplayerServerPinger(
        Log log,
        ModuleMenuUnload unload,
        AppClientOptions clientOptions,
        ModuleClientTls clientTls,
        ModuleMultiplayerServerCache serverCache)
    {
        this.log = log;
        this.clientOptions = clientOptions;
        this.clientTls = clientTls;
        this.serverCache = serverCache;
        unload.Add(CancelAll);
    }

    public ServerPingResult? this[ServerAddress address] =>
        tasks.TryGetValue(address, out var task) ? task.Result : null;

    public void PingAll(ReadOnlySpan<ServerEntry> servers)
    {
        CancelAll();

        foreach (var server in servers)
            PingOne(server.Address);
    }

    private void CancelAll()
    {
        foreach (var task in tasks.Values)
            task.Cancel();

        tasks.Clear();
    }

    private void PingOne(ServerAddress address)
    {
        if (tasks.ContainsKey(address))
            return;

        var task = new ServerPingTask(address);
        tasks[address] = task;

        var thread = new Thread(() => RunPingTask(task))
        {
            IsBackground = true,
            Name = $"Craftdig ping {address}",
        };
        thread.Start();
    }

    private void RunPingTask(ServerPingTask task)
    {
        Thread? loopThread = null;
        Thread? pushThread = null;
        using var done = new ManualResetEventSlim(false);

        try
        {
            var socket = Connect(task);
            task.AttachSocket(socket);
            var result = new PingReply();
            var loop = CreateLoop(result, done);
            (loopThread, pushThread) = StartThreads(loop, socket, task.Cancellation);

            socket.Send(new ServerStatusCommand()
            {
                Timestamp = Stopwatch.GetTimestamp(),
                DescriptionHash = serverCache.DescriptionHash(task.Address),
                IconHash = serverCache.IconHash(task.Address)
            });
            done.Wait(2000, task.Cancellation);
            task.Result = result.Snapshot();
            serverCache.Save(task.Address, task.Result);
        }
        catch (OperationCanceledException) when (task.Cancellation.IsCancellationRequested)
        {
        }
        catch (Exception e) when (e is IOException or InvalidDataException or SocketException or
            AuthenticationException or ObjectDisposedException)
        {
            task.Result = new() { Success = false };
        }
        finally
        {
            task.Cancel();
            loopThread?.Join();
            pushThread?.Join();
            task.Complete();
        }
    }

    private static (Thread Loop, Thread Push) StartThreads(NetLoop loop, NetSocket socket, CancellationToken token)
    {
        var loopThread = new Thread(() =>
        {
            try
            {
                loop.Run(socket);
            }
            catch (Exception e) when (e is IOException or InvalidDataException or SocketException or ObjectDisposedException)
            {
            }
        })
        {
            IsBackground = true,
            Name = "Craftdig ping receive",
        };
        var pushThread = new Thread(() =>
        {
            try
            {
                socket.Push(token);
            }
            catch (Exception e) when (e is IOException or SocketException or ObjectDisposedException)
            {
            }
        })
        {
            IsBackground = true,
            Name = "Craftdig ping send",
        };
        loopThread.Start();
        pushThread.Start();
        return (loopThread, pushThread);
    }

    private NetSocket Connect(ServerPingTask task)
    {
        var tcp = task.Tcp;
        tcp.ConnectAsync(task.Address.Host, task.Address.Port, task.Cancellation).GetAwaiter().GetResult();
        Stream stream = clientOptions.UseRawTcp ? tcp.GetStream() : clientTls.Connect(tcp, task.Address.Host);
        return new(log, tcp, stream);
    }

    private NetLoop CreateLoop(PingReply result, ManualResetEventSlim done)
    {
        var loop = new NetLoop(log);
        loop.Register((NetSocket _, PongCommand cmd) =>
            result.Ping = Stopwatch.GetElapsedTime(cmd.Ping.Timestamp));
        loop.Register((NetSocket _, ServerPopulationCommand cmd) =>
        {
            result.MaxPlayers = cmd.MaxPlayers;
            result.CurrentPlayers = cmd.CurrentPlayers;
        });
        loop.Register((NetSocket _, ServerDescriptionCommand _, ReadOnlySpan<byte> data) =>
            result.Description = Encoding.UTF8.GetString(data));
        loop.Register((NetSocket _, ServerIconCommand _, ReadOnlySpan<byte> data) =>
            result.IconData = data.ToArray());
        loop.Register<ServerStatusDoneCommand>(done.Set);
        return loop;
    }

    private record PingReply
    {
        public TimeSpan? Ping { get; set; }
        public int? MaxPlayers { get; set; }
        public int? CurrentPlayers { get; set; }
        public string? Description { get; set; }
        public byte[]? IconData { get; set; }

        public ServerPingResult Snapshot() => new()
        {
            Success = Ping != null,
            Ping = Ping,
            MaxPlayers = MaxPlayers,
            CurrentPlayers = CurrentPlayers,
            Description = Description,
            IconData = IconData,
        };
    }
}
