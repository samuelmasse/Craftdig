namespace Craftdig;

[DimensionLoader]
public class DimensionBackendUnloader(
    DimensionChunkBackend chunkBackend,
    DimensionEntStorage entStorage)
{
    public void Run()
    {
        chunkBackend.Stop();
        entStorage.Stop();
    }
}
