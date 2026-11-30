namespace Craftdig;

[World]
public class WorldSaveSession(WorldPaths paths)
{
    private SafeFileHandle? handle;

    public WorldPaths Paths => paths;
    public bool IsOpen => handle != null;

    public void Open()
    {
        if (handle != null)
            throw new InvalidOperationException("World save session is already open.");

        handle = paths.OpenWriterLock();
    }

    public void EnsureOpen()
    {
        if (handle == null)
            throw new InvalidOperationException("World save session must be opened before persistence starts.");
    }

    public void Close()
    {
        handle?.Dispose();
        handle = null;
    }
}
