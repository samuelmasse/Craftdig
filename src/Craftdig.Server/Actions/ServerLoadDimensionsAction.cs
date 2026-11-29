namespace Craftdig;

[Server]
public class ServerLoadDimensionsAction(WorldScope worldScope, WorldDimensions dimensions)
{
    public void Run()
    {
        worldScope.Scope<WorldLoaderScope>()
            .Run(x => x.Get<WorldLoader>().Run())
            .Run(x => x.Get<WorldServerLoader>().Run())
            .Run(x => x.Get<WorldBackendLoader>().Run());
        dimensions.Load((_, loader) => loader.Get<DimensionServerLoader>().Run());
    }
}
