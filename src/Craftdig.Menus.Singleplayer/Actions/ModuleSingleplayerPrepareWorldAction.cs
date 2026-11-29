namespace Craftdig;

[Module]
public class ModuleSingleplayerPrepareWorldAction(
    Log log,
    ModuleScope scope,
    ModuleWorldSession session,
    ModuleEnts definitions,
    InjectorScopeGraph graph,
    ModuleReadWorldMetaAction readWorldMetaAction)
{
    public void Run(WorldPaths paths)
    {
        var worldScope = graph.Scope<WorldScope>(
                scope,
                Path.GetFileName(paths.Root))
            .With(paths);
        worldScope.Get<WorldSaveSession>().Open();
        worldScope.Add(readWorldMetaAction.Read(paths));
        graph.Run<WorldLoaderScope>(
            worldScope,
            "World load",
            loader =>
            {
                loader.Get<WorldLoader>().Run();
                loader.Get<WorldBackendLoader>().Run();
                loader.Get<WorldFrontendLoader>().Run();
            });

        var dimensions = worldScope.Get<WorldDimensions>();
        int meshPoolCount = definitions.Count(ent => ent.IsDimension);
        dimensions.Load((dimension, loader) =>
        {
            dimension.Get<DimensionChunkReceiverHandlers>().Add(dimension.Get<DimensionChunkFrontendReceiver>().Receive);
            dimension.Get<DimensionChunkUnloaderHandlers>().Add(dimension.Get<DimensionChunkFrontendUnloader>().Unload);
            loader.Get<DimensionFrontendLoader>().Run(meshPoolCount);
        });
        session.Load(worldScope.Get<WorldSingleplayerUnloadAction>().Run);
        var id = worldScope.Get<WorldPlayerFiles>().LocalId();
        if (worldScope.Get<WorldPlayerProfiles>().Open(id, out var profile, out var record) is { } profileError)
        {
            log.Error("Cannot open player in {0}: {1}", paths.Root, profileError);
            session.Unload();
            return;
        }

        var destination = dimensions.ForPlayer(profile);
        if (destination.Get<DimensionPlayerBodies>().Open(profile, record, out var player) is { } bodyError)
        {
            log.Error("Cannot open player in {0}: {1}", paths.Root, bodyError);
            session.Unload();
            return;
        }

        destination.Get<DimensionPlayerSpawn>().Prepare(player);
        destination.New<DimensionSingleplayerLoadingState>().Open(player);
    }
}
