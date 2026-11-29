namespace Craftdig;

[World]
public class WorldSocketLoop(
    Log log,
    WorldNetLoop loop,
    WorldSocket socket,
    WorldIndicesUpdateReceiver indices,
    WorldIdentityCache identityCache,
    WorldPingReceiver pingReceiver,
    WorldPongReceiver pongReceiver)
{
    private readonly object gate = new();
    private BeginTerrainLoadCommand? pending;
    private bool stopped;

    private Thread? thread;
    private Thread? pushThread;

    public BeginTerrainLoadCommand? PendingArrival
    {
        get { lock (gate) return pending; }
    }

    public void Start()
    {
        loop.Register<PlayerJoinedCommand, byte>(identityCache.PlayerJoined);
        loop.Register<PlayerLeftCommand, byte>(identityCache.PlayerLeft);
        loop.RegisterRaw<PingCommand>(pingReceiver.Receive);
        loop.Register<PongCommand>(pongReceiver.Receive);
        loop.Register<WorldIndicesUpdateCommand, byte>(indices.Receive);
        loop.Register<BeginTerrainLoadCommand>(EnterDimension);

        thread = new Thread(Loop);
        thread.Start();

        pushThread = new Thread(Push);
        pushThread.Start();
    }

    private void EnterDimension(BeginTerrainLoadCommand arrival)
    {
        lock (gate)
        {
            if (stopped)
                return;
            // Pause the ordered stream until the main thread has installed the destination's receivers.
            pending = arrival;
            while (!stopped && pending.HasValue)
                Monitor.Wait(gate);
        }
    }

    public void ViewReady()
    {
        lock (gate)
        {
            socket.Send<DimensionReadyCommand>();
            pending = null;
            Monitor.Pulse(gate);
        }
    }

    public void Stop()
    {
        socket.Disconnect();
        lock (gate)
        {
            stopped = true;
            Monitor.Pulse(gate);
        }
        thread?.Join();
        pushThread?.Join();
    }

    private void Loop()
    {
        try
        {
            loop.Run(socket);
        }
        catch (Exception e) when (e is IOException or InvalidDataException or SocketException or ObjectDisposedException)
        {
            if (socket.Connected)
                log.Warn("Multiplayer receive loop ended: {0}", e.Message);
        }
        finally
        {
            socket.Disconnect();
        }
    }

    private void Push()
    {
        try
        {
            socket.Push(default);
        }
        catch
        {
            if (socket.Connected)
                throw;
        }
    }
}
