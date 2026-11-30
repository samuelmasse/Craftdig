namespace Craftdig;

[World]
public class WorldPresenceInbox : IDisposable
{
    private const int MaxMessages = ProtocolLimits.MaxPresencePlayers * 4;
    private const int MaxBytes = 8 * 1024 * 1024;

    private readonly Lock gate = new();
    private readonly Queue<byte[]>[] lanes = [[], [], []];
    private AutoResetEvent? workReady;
    private int queuedBytes;
    private bool accepting;

    public void Open()
    {
        lock (gate)
        {
            workReady ??= new(false);
            accepting = true;
        }
    }

    public void Close()
    {
        lock (gate)
        {
            accepting = false;

            foreach (var lane in lanes)
                lane.Clear();

            queuedBytes = 0;
            workReady?.Set();
        }
    }

    public void Enqueue(WorldPresenceLane lane, ReadOnlySpan<byte> data)
    {
        lock (gate)
        {
            if (!accepting)
                return;

            int messageCount = 0;

            foreach (var queue in lanes)
                messageCount += queue.Count;

            if (messageCount >= MaxMessages || queuedBytes + data.Length > MaxBytes)
                return;

            lanes[(int)lane].Enqueue(data.ToArray());
            queuedBytes += data.Length;
            workReady?.Set();
        }
    }

    public bool TryDequeue(WorldPresenceLane lane, [NotNullWhen(true)] out byte[]? body)
    {
        lock (gate)
        {
            if (!lanes[(int)lane].TryDequeue(out body))
                return false;

            queuedBytes -= body.Length;
            return true;
        }
    }

    public void SignalWork()
    {
        lock (gate)
            workReady?.Set();
    }

    public void WaitForWork(TimeSpan timeout)
    {
        AutoResetEvent? ready;

        lock (gate)
            ready = accepting ? workReady : null;

        ready?.WaitOne(timeout);
    }

    public void Dispose()
    {
        lock (gate)
        {
            accepting = false;
            workReady?.Dispose();
            workReady = null;
        }
    }
}
