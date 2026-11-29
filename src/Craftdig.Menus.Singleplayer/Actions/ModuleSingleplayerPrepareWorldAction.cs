namespace Craftdig;

[Module]
public class ModuleSingleplayerPrepareWorldAction(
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
        var profile = worldScope.Get<WorldEntRegionStates>()[default].Ents.FirstOrDefault(ent => ent.IsWorldPlayer);
        var destination = dimensions.ForPlayer(profile);
        var player = destination.Get<DimensionSingleplayerFindPlayerAction>().Run(profile);
        destination.New<DimensionSingleplayerLoadingState>().Open(player);
    }
}
