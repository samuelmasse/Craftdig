namespace Craftdig;

public class TimedRegionFileHandles
{
    private readonly Lock gate = new();
    private readonly Dictionary<string, SafeFileHandle> handles = [];
    private readonly Dictionary<SafeFileHandle, long> dirty = [];
    private readonly List<SafeFileHandle> batch = [];

    public SafeFileHandle Open(string file)
    {
        lock (gate)
            return GetOrOpenLocked(file);
    }

    public SafeFileHandle OpenForWrite(string file)
    {
        lock (gate)
        {
            var handle = GetOrOpenLocked(file);
            dirty.TryAdd(handle, Stopwatch.GetTimestamp());
            return handle;
        }
    }

    public void Flush()
    {
        lock (gate)
        {
            if (dirty.Count == 0)
                return;

            foreach (var (handle, since) in dirty)
            {
                if (Stopwatch.GetElapsedTime(since).TotalSeconds >= 1)
                    batch.Add(handle);
            }

            foreach (var handle in batch)
                dirty.Remove(handle);
        }

        foreach (var handle in batch)
            RandomAccess.FlushToDisk(handle);

        batch.Clear();
    }

    public void Drain()
    {
        lock (gate)
        {
            foreach (var handle in handles.Values)
                batch.Add(handle);

            handles.Clear();
            dirty.Clear();
        }

        foreach (var handle in batch)
        {
            using (handle)
                RandomAccess.FlushToDisk(handle);
        }

        batch.Clear();
    }

    private SafeFileHandle GetOrOpenLocked(string file)
    {
        if (!handles.TryGetValue(file, out var handle))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            handle = File.OpenHandle(file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read, FileOptions.RandomAccess);
            handles.Add(file, handle);
        }

        return handle;
    }
}
