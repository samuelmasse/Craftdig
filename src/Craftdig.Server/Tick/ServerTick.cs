namespace Craftdig;

[Server]
public class ServerTick(
    WorldDimensions dimensions,
    WorldServer world,
    ServerSockets sockets,
    ServerPlayerRequests players,
    ServerRosterPings rosterPings,
    ServerKicker kicker)
{
    public void Tick()
    {
        var connected = sockets.BeginTick();
        kicker.Tick(connected);
        players.Tick(connected);
        world.Tick();

        foreach (var dimension in dimensions.Loaded)
            dimension.Get<DimensionServer>().Tick();

        world.Stream();

        foreach (var dimension in dimensions.Loaded)
            dimension.Get<DimensionServer>().Stream();

        rosterPings.Tick();
        sockets.ReleaseCompleted();
    }
}
