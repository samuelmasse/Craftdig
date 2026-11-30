namespace Craftdig;

public class RegionFileCache
{
    private readonly Dictionary<string, SafeFileHandle> handles = [];

    public SafeFileHandle this[string file]
    {
        get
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

    public void Drain()
    {
        foreach (var handle in handles.Values)
        {
            using (handle)
                RandomAccess.FlushToDisk(handle);
        }

        handles.Clear();
    }

    public void Drain(ReadOnlySpan<string> files)
    {
        foreach (string file in files)
        {
            if (!handles.Remove(file, out var handle))
                continue;

            using (handle)
                RandomAccess.FlushToDisk(handle);
        }
    }
}
