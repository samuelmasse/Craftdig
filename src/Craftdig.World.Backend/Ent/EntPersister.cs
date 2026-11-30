namespace Craftdig;

public class EntPersister(EntRegionWriter writer)
{
    private readonly PriorityQueue<Persistence, long> queue = new();
    private readonly Random rng = new();

    public void MarkDirty(EntMutIdx ent, int index)
    {
        if (ent.IsLoading)
            return;

        int page = index / 64;
        int sub = index % 64;

        var dirty = ent.DirtyComponents ??= new ulong[1];

        if (page >= dirty.Length)
        {
            var next = new ulong[page + 1];
            dirty.CopyTo(next);
            dirty = next;
            ent.DirtyComponents = dirty;
        }

        dirty[page] |= 1UL << sub;

        if (!ent.IsDirty)
        {
            Schedule(ent);
            ent.IsDirty = true;
        }
    }

    public void Frame()
    {
        long now = Stopwatch.GetTimestamp();

        while (queue.Count > 0 && queue.Peek().Time < now)
        {
            var (ent, _) = queue.Dequeue();
            Write(ent);
        }
    }

    public void Drain()
    {
        while (queue.Count > 0)
        {
            var (ent, _) = queue.Dequeue();
            Write(ent);
        }
    }

    public void Schedule(EntMutIdx ent)
    {
        long delay = rng.Next(500, 750) * Stopwatch.Frequency / 1000;
        long time = Stopwatch.GetTimestamp() + delay;
        queue.Enqueue(new(ent, time), time);
    }

    public void Erase(EntMutIdx ent)
    {
        if (ent.Ploc != null)
            writer.Erase(ent);
    }

    private void Write(EntMutIdx ent)
    {
        if (!ent.IsAlive || !ent.IsDirty)
            return;

        writer.Write(ent);
        ent.IsDirty = false;
        ent.DirtyComponents?.AsSpan().Clear();
    }

    private readonly record struct Persistence(EntMutIdx Ent, long Time);
}
