namespace Craftdig;

[Dimension]
public class DimensionChunkThreads(
    ModuleEnts definitions,
    DimensionChunkThreadWorkQueue queue,
    DimensionChunkThreadOutputBag output,
    DimensionChunkThreadWorker worker)
{
    private readonly List<Thread> threads = [];
    private bool stop;

    public void Start()
    {
        int dimensions = 0;

        foreach (var ent in definitions.Span)
        {
            if (ent.IsDimension)
                dimensions++;
        }

        int count = Math.Clamp((Environment.ProcessorCount - 1) / 2, 1, 8);
        count = Math.Max(1, count / Math.Max(1, dimensions));

        for (int i = 0; i < count; i++)
        {
            var t = new Thread(Loop);
            t.Start();
            threads.Add(t);
        }
    }

    public void Stop()
    {
        Volatile.Write(ref stop, true);
        queue.Release(ushort.MaxValue);

        foreach (var t in threads)
            t.Join();

        queue.Dispose();

        while (output.TryTake(out var item))
        {
            item.Blocks.Fill(default);
            item.Light.Clear();
        }
    }

    private void Loop()
    {
        while (true)
        {
            queue.Wait();

            if (Volatile.Read(ref stop))
                break;

            if (queue.TryDequeue(out var input))
                worker.Work(input);
        }
    }
}
