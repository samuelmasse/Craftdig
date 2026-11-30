namespace Craftdig;

[World]
public class WorldSingleplayerUnloadAction(
    InjectorScopeGraph graph,
    WorldScope worldScope,
    WorldDimensions dimensions)
{
    private PlayerScope? playerScope;

    public void Attach(PlayerScope player) => playerScope = player;

    public void Detach()
    {
        if (playerScope == null)
            return;

        playerScope.Get<PlayerMetrics>().Stop();
        graph.End(playerScope, ending =>
        {
            var loader = ending.Scope<PlayerLoaderScope>();
            loader.Get<PlayerFrontendUnloader>().Run();
            loader.Get<PlayerUnloader>().Run();
        });
        playerScope = null;
    }

    public void Run()
    {
        Detach();
        dimensions.Unload(loader => loader.Get<DimensionFrontendUnloader>().Run());

        graph.End(worldScope, ending =>
        {
            var loader = ending.Scope<WorldLoaderScope>();
            loader.Get<WorldFrontendUnloader>().Run();
            loader.Get<WorldBackendUnloader>().Run();
            loader.Get<WorldUnloader>().Run();
        });
    }
}
