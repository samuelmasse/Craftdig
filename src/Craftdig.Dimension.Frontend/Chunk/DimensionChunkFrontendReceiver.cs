namespace Craftdig;

[Dimension]
public class DimensionChunkFrontendReceiver(DimensionChunkRenderScheduler chunkRenderScheduler)
{
    public void Receive(EntMutIdx chunk)
    {
        chunk.Unrendered = 0;
        chunk.Rendered = 0;
        chunkRenderScheduler.Add(chunk.Cloc);
    }
}
