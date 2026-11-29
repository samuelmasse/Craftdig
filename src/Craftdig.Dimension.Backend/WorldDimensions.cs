namespace Craftdig;

[World]
public class WorldDimensions(ModuleEnts definitions, WorldScope world, InjectorScopeGraph graph)
{
    private readonly Dictionary<Ent, DimensionScope> scopes = [];
    public Dictionary<Ent, DimensionScope>.ValueCollection Loaded => scopes.Values;

    public DimensionScope ForPlayer(Ent profile)
    {
        if (profile.WorldDimension != default)
            return Get(profile.WorldDimension);

        return Get(definitions.Single(ent => ent.IsDimension && ent.IsPlayerStart));
    }

    public DimensionScope Get(Ent definition) => scopes[definition];

    public bool TryMovePlayer(Guid id, Ent from, Ent to, out EntMutIdx body)
    {
        var origin = Get(from);
        var source = origin.Get<DimensionPlayerIndex>();
        var player = source[id];
        var destination = Get(to).Get<DimensionPlayerTravel>();

        if (player.OpenSlotCount != 0)
            origin.Get<DimensionInventoryBackend>().Close(player);

        if (!destination.TryCreateBody(player, out body))
            return false;

        source.Release(id);
        return true;
    }

    public void Load(Action<DimensionScope, DimensionLoaderScope> configure)
    {
        foreach (var definition in definitions.Span)
        {
            if (!definition.IsDimension)
                continue;
            var scope = graph.Scope<DimensionScope>(world, definition.Name)
                .With(new DimensionEnt(definition))
                .With(x => new DimensionTerrainGenerator((ITerrainGenerator)x.Get(definition.TerrainGeneratorType)))
                .With(x => new DimensionBiomeGenerator(definition.BiomeGeneratorType is { } biome ? (IBiomeGenerator)x.Get(biome) : null));
            scope.Get<DimensionChunkReceiverHandlers>().Add(scope.Get<DimensionEntChunkBackendReceiver>().Receive);
            var stations = scope.Get<DimensionStationIndex>();
            scope.Get<DimensionChunkReceiverHandlers>().Add(stations.LoadChunk);
            var unload = scope.Get<DimensionChunkUnloaderHandlers>();
            unload.Add(stations.UnloadChunk);
            unload.Add(scope.Get<DimensionChunkBackendUnloader>().Unload);
            unload.Add(scope.Get<DimensionEntChunkBackendUnloader>().Unload);
            graph.Run<DimensionLoaderScope>(scope, "Dimension load", loader =>
            {
                loader.Get<DimensionLoader>().Run();
                loader.Get<DimensionBackendLoader>().Run();
                configure(scope, loader);
            });
            scopes.Add(definition, scope);
        }
    }

    public void Unload(Action<DimensionLoaderScope> beforeUnload)
    {
        foreach (var scope in Loaded)
        {
            graph.End(scope, ending =>
            {
                var loader = ending.Scope<DimensionLoaderScope>();
                beforeUnload(loader);
                loader.Get<DimensionBackendUnloader>().Run();
                loader.Get<DimensionUnloader>().Run();
            });
        }
        scopes.Clear();
    }
}
