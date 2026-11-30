namespace Craftdig;

[WorldLoader]
public class WorldBackendUnloader(
    ModuleWriteWorldStateAction writeWorldStateAction,
    WorldPaths paths,
    WorldPlayerFiles players,
    WorldSaveSession session,
    WorldEntStorage entStorage)
{
    public void Run()
    {
        writeWorldStateAction.Write(new(DateTimeOffset.UtcNow), paths);
        entStorage.Stop();
        players.Drain();
        session.Close();
    }
}
