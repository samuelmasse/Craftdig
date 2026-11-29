namespace Craftdig;

[DimensionLoader]
public class DimensionServerUnloader(DimensionPlayerSocketsCleaner playerSockets)
{
    public void Run() => playerSockets.Tick();
}
