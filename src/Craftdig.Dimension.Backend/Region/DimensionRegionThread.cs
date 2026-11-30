namespace Craftdig;

[Dimension]
public class DimensionRegionThread(
    DimensionRegionThreadWorkQueue queue,
    DimensionRegionThreadWorker worker,
    DimensionRegionThreadTimer timer,
    DimensionRegionThreadFileHandles fileHandles)
{
    private Thread? thread;
    private bool stop;

    public void Start()
    {
        thread = new(Loop);
        thread.Start();

        timer.Start();
    }

    public void Stop()
    {
        if (thread == null)
            return;

        timer.Stop();
        Volatile.Write(ref stop, true);
        queue.Release(ushort.MaxValue);
        thread.Join();
        queue.Dispose();
        worker.Flush();
        fileHandles.Drain();
    }

    private void Loop()
    {
        while (true)
        {
            queue.Wait();

            if (Volatile.Read(ref stop) && queue.Count == 0)
                break;

            if (queue.TryDequeue(out var input))
                worker.Work(input);
        }
    }
}
