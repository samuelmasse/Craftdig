namespace Craftdig;

[WorldLoader]
public class WorldBackendLoader(
    Log log,
    ModuleWriteWorldStateAction changeWorldStateAction,
    WorldSaveSession session,
    WorldModuleIndicesLoader moduleIndicesLoader,
    WorldEntIdxContext context,
    WorldEntIndex entIndex,
    WorldEntStorage entStorage,
    WorldUniverseLoader universeLoader)
{
    public void Run()
    {
        session.EnsureOpen();
        changeWorldStateAction.Write(new(DateTimeOffset.UtcNow), session.Paths);
        moduleIndicesLoader.Run();

        context.AddIndex(entIndex.Remove).OnChange<Guid, WorldComponents.Id>(entIndex.Update);
        entStorage.Register(context);
        entStorage.Start();

        var region = entStorage.States[default];
        universeLoader.Run(region);
        log.Info("Loaded {0} world ents", region.Ents.Count);
    }
}
