namespace Craftdig;

public class EntFlushTimer(TimedRegionFileHandles fileHandles, EntPersister persister)
{
    private readonly Lock gate = new();
    private Timer? timer;
    private bool stop;

    public void Start() => timer = new(_ => Tick(), null, 0, 500);

    public void Stop()
    {
        lock (gate)
        {
            stop = true;
            timer?.Dispose();
            timer = null;

            persister.Drain();
            fileHandles.Drain();
        }
    }

    private void Tick()
    {
        lock (gate)
        {
            if (stop)
                return;

            fileHandles.Flush();
        }
    }
}
