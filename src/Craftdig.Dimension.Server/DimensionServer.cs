namespace Craftdig;

[Dimension]
public class DimensionServer(
    Log log,
    DimensionContext context,
    DimensionBackend backend,
    DimensionPendingMovement pendingMovement,
    DimensionEntStreamer entStreamer,
    DimensionPositionStreamer positionStreamer,
    DimensionChunkStreamerRequester chunkStreamerRequester,
    DimensionSectionUpdateStreamer sectionUpdateStreamer,
    DimensionLightUpdateStreamer lightUpdateStreamer,
    DimensionSectionReminder sectionReminder,
    DimensionRigidBag rigidBag,
    DimensionPlayerSocketsCleaner playerSocketsCleaner)
{
    public void Tick()
    {
        context.Frame();

        playerSocketsCleaner.Tick();
        pendingMovement.Tick();

        context.Tick();
        backend.Tick();

        backend.Frame();

        log.Trace("{0} rigids", rigidBag.Ents.Length);
    }

    public void Stream()
    {
        entStreamer.Stream();
        chunkStreamerRequester.Tick();
        sectionUpdateStreamer.Tick();
        lightUpdateStreamer.Tick();
        sectionReminder.Tick();
        positionStreamer.Tick();
    }
}
