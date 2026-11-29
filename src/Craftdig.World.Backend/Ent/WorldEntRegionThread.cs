namespace Craftdig;

[World]
public class WorldEntRegionThread(
    WorldEntRegionFileHandles fileHandles,
    WorldEntPersister entPersister)
{
    private Timer? timer;
    private bool stop;

    public void Start()
    {
        timer = new((x) => Tick(), null, 0, 500);
    }

    public void Stop()
    {
        lock (this)
        {
            timer?.Dispose();
            stop = true;

            entPersister.Drain();
            fileHandles.Drain();
        }
    }

    private void Tick()
    {
        lock (this)
        {
            if (stop)
                return;

            fileHandles.Flush();
        }
    }
}
