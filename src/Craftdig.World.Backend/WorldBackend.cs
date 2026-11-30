namespace Craftdig;

[World]
public class WorldBackend(WorldClock clock, WorldEntStorage entStorage)
{
    public void Tick()
    {
        clock.Tick();
    }

    public void Frame()
    {
        entStorage.Frame();
    }
}
