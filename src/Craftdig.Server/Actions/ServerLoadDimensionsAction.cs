namespace Craftdig;

[Server]
public class ServerLoadDimensionsAction(
    InjectorScopeGraph graph,
    WorldScope worldScope,
    WorldDimensions dimensions)
{
    public void Run()
    {
        graph.Run<WorldLoaderScope>(worldScope, "World load", loader =>
        {
            loader.Get<WorldLoader>().Run();
            loader.Get<WorldServerLoader>().Run();
            loader.Get<WorldBackendLoader>().Run();
        });
        dimensions.Load((_, loader) => loader.Get<DimensionServerLoader>().Run());
    }
}
