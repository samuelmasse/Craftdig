namespace Craftdig;

[World]
public class WorldSocketLoop(
    Log log,
    WorldNetLoop loop,
    WorldSocket socket,
    WorldIndicesUpdateReceiver indices,
    WorldIdentityCache identityCache,
    WorldPingReceiver pingReceiver,
    WorldEntSyncSchemaReceiver schemaReceiver)
{
    private LoopState state = new() { Gate = new() };

    public BeginTerrainLoadCommand? PendingArrival
    {
        get { lock (state.Gate) return state.Pending; }
    }

    public void Start()
    {
        loop.Register<PlayerJoinedCommand, byte>(identityCache.PlayerJoined);
        loop.Register<PlayerLeftCommand, byte>(identityCache.PlayerLeft);
        loop.RegisterRaw<PingCommand>(pingReceiver.Receive);
        loop.Register<WorldIndicesUpdateCommand, byte>(indices.Receive);
        loop.Register<EntSyncSchemaCommand>(schemaReceiver.Receive);
        loop.Register<BeginTerrainLoadCommand>(EnterDimension);

        state.ReceiveThread = new Thread(Loop);
        state.ReceiveThread.Start();

        state.PushThread = new Thread(Push);
        state.PushThread.Start();
    }

    public void ViewReady()
    {
        lock (state.Gate)
        {
            socket.Send<DimensionReadyCommand>();
            state.Pending = null;
            Monitor.Pulse(state.Gate);
        }
    }

    public void Stop()
    {
        socket.Disconnect();

        lock (state.Gate)
        {
            state.Stopped = true;
            Monitor.Pulse(state.Gate);
        }

        state.ReceiveThread?.Join();
        state.PushThread?.Join();
    }

    private void EnterDimension(BeginTerrainLoadCommand arrival)
    {
        lock (state.Gate)
        {
            if (state.Stopped)
                return;

            // Pause the ordered stream until the main thread has installed the destination's receivers.
            state.Pending = arrival;

            while (!state.Stopped && state.Pending.HasValue)
                Monitor.Wait(state.Gate);
        }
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
        catch (Exception e) when (e is IOException or SocketException or ObjectDisposedException)
        {
            if (socket.Connected)
                log.Warn("Multiplayer send loop ended: {0}", e.Message);
        }
        finally
        {
            socket.Disconnect();
        }
    }

    private struct LoopState
    {
        public object Gate;
        public BeginTerrainLoadCommand? Pending;
        public bool Stopped;
        public Thread? ReceiveThread;
        public Thread? PushThread;
    }
}
