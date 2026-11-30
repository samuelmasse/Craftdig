namespace Craftdig;

[Dimension]
public class DimensionServerStreamers(
    DimensionEntStreamer entStreamer,
    DimensionChunkStreamerRequester chunkStreamerRequester,
    DimensionSectionUpdateStreamer sectionUpdateStreamer,
    DimensionLightUpdateStreamer lightUpdateStreamer,
    DimensionPositionStreamer positionStreamer)
{
    public void Stream()
    {
        entStreamer.Stream();
        chunkStreamerRequester.Tick();
        sectionUpdateStreamer.Tick();
        lightUpdateStreamer.Tick();
        positionStreamer.Tick();
    }
}
