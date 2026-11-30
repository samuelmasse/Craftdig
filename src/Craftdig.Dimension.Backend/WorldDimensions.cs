namespace Craftdig;

[World]
public class WorldDimensions(InjectorScopeGraph graph, ModuleEnts definitions, WorldScope world)
{
    private readonly Dictionary<Ent, DimensionScope> scopes = [];

    public Dictionary<Ent, DimensionScope>.ValueCollection Loaded => scopes.Values;

    public DimensionScope ForPlayer(Ent profile)
    {
        if (profile.WorldDimension != default)
            return Get(profile.WorldDimension);

        Ent start = default;

        foreach (var ent in definitions.Span)
        {
            if (ent.IsDimension && ent.IsPlayerStart)
                start = start == default ? ent : throw new InvalidOperationException("Multiple player start dimensions found.");
        }

        if (start == default)
            throw new InvalidOperationException("No player start dimension found.");

        return Get(start);
    }

    public DimensionScope Get(Ent definition) => scopes[definition];

    public bool TryMovePlayer(Guid id, Ent from, Ent to, out EntMutIdx body)
    {
        var origin = Get(from);
        var source = origin.Get<DimensionPlayerIndex>();
        var player = source[id];
        var destination = Get(to).Get<DimensionPlayerTravel>();

        if (!destination.TryFindLanding(player, out var landing))
        {
            body = default;
            return false;
        }

        if (player.OpenSlotCount != 0)
            origin.Get<DimensionInventoryBackend>().Close(player);

        body = destination.CreateBody(player, landing);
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
