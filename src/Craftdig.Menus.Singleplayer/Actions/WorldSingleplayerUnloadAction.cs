namespace Craftdig;

[World]
public class WorldSingleplayerUnloadAction(
    WorldScope worldScope,
    WorldDimensions dimensions,
    InjectorScopeGraph graph)
{
    private PlayerScope? playerScope;

    public void Attach(PlayerScope player) => playerScope = player;

    public void Detach()
    {
        if (playerScope != null)
        {
            playerScope.Get<PlayerMetrics>().Stop();
            playerScope.Get<PlayerGl>().Dispose();
            graph.End(playerScope);
            playerScope = null;
        }
    }

    public void Run()
    {
        Detach();
        dimensions.Unload((_, loader) => loader.Get<DimensionFrontendUnloader>().Run());

        graph.End(
            worldScope,
            ending =>
            {
                var loader =
                    ending.Scope<WorldLoaderScope>();
                loader.Get<WorldFrontendUnloader>().Run();
                loader.Get<WorldBackendUnloader>().Run();
                loader.Get<WorldUnloader>().Run();
            });
    }
}
