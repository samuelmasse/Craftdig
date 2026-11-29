namespace Craftdig;

public class RegionFileHandles
{
    private readonly Lock gate = new();
    private readonly Dictionary<string, SafeFileHandle> handles = [];
    private readonly Dictionary<SafeFileHandle, long> dirty = [];

    public SafeFileHandle this[string file]
    {
        get
        {
            lock (gate)
            {
                if (!handles.TryGetValue(file, out var handle))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                    handle = File.OpenHandle(file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read, FileOptions.RandomAccess);
                    handles.Add(file, handle);
                }
                dirty.TryAdd(handle, Stopwatch.GetTimestamp());
                return handle;
            }
        }
    }

    public void Flush()
    {
        List<SafeFileHandle> batch = [];
        lock (gate)
        {
            foreach (var (handle, since) in dirty)
                if (Stopwatch.GetElapsedTime(since).TotalSeconds >= 1)
                    batch.Add(handle);

            foreach (var handle in batch)
                dirty.Remove(handle);
        }
        foreach (var handle in batch)
            RandomAccess.FlushToDisk(handle);
    }

    public void Drain() => Drain(handles.Keys.ToArray());

    public void Drain(ReadOnlySpan<string> files)
    {
        // The owning region worker or timer is quiescent before closing handles.
        foreach (string file in files)
        {
            if (!handles.Remove(file, out var handle))
                continue;
            dirty.Remove(handle);
            using (handle)
                RandomAccess.FlushToDisk(handle);
        }
    }
}
