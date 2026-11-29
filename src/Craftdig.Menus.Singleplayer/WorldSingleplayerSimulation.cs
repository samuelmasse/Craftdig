namespace Craftdig;

[World]
public class WorldSingleplayerSimulation(WorldBackend world, WorldDimensions dimensions)
{
    public void Tick()
    {
        world.Tick();
        foreach (var scope in dimensions.Loaded)
        {
            scope.Get<DimensionContext>().Tick();
            scope.Get<DimensionBackend>().Tick();
        }
    }

    public void Frame(DimensionScope viewed)
    {
        world.Frame();
        foreach (var scope in dimensions.Loaded)
        {
            scope.Get<DimensionBackend>().Frame();
            if (scope != viewed)
            {
                scope.Get<DimensionSectionInvalidation>().Frame();
                scope.Get<DimensionContext>().Frame();
            }
        }
    }
}
