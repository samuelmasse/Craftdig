namespace Craftdig;

[Dimension]
public class DimensionServer(
    Log log,
    DimensionContext context,
    DimensionRigidBag rigidBag,
    DimensionBackend backend,
    DimensionPlayerSocketsCleaner playerSocketsCleaner,
    DimensionPendingMovement pendingMovement,
    DimensionServerStreamers streamers)
{
    public void Tick()
    {
        context.Frame();

        playerSocketsCleaner.Tick();
        pendingMovement.Tick();

        context.Tick();
        backend.Tick();

        backend.Frame();

        if (log.Level >= LogLevel.Trace)
            log.Trace("{0} rigids", rigidBag.Ents.Length);
    }

    public void Stream() => streamers.Stream();
}
