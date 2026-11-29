namespace Craftdig;

[WorldLoader]
public class WorldUnloader(Log log, WorldEntArena entArena)
{
    public void Run()
    {
        entArena.Dispose();
        log.Info("World unloaded");
    }
}
