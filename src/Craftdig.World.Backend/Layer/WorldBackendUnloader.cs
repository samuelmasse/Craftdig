namespace Craftdig;

[WorldLoader]
public class WorldBackendUnloader(
    ModuleWriteWorldStateAction writeWorldStateAction,
    WorldPaths paths,
    WorldSaveSession session,
    WorldEntRegionThread entRegionThread)
{
    public void Run()
    {
        writeWorldStateAction.Write(new(DateTimeOffset.UtcNow), paths);
        entRegionThread.Stop();
        session.Close();
    }
}
