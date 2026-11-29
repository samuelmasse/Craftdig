namespace Craftdig;

[World]
public class WorldSaveSession(WorldPaths paths)
{
    private SafeFileHandle? handle;

    public void Open() => handle = paths.OpenWriterLock();
    public void Close() => handle?.Dispose();
}
