namespace Craftdig;

[DimensionLoader]
public class DimensionServerLoader(
    DimensionEntSyncCatalog catalog,
    DimensionEntIdxContext context,
    DimensionScratchedBag scratchedBag,
    DimensionEntScratched scratched,
    DimensionServerEntDisposeTracker entDisposeTracker)
{
    public void Run()
    {
        context.AddBag(scratchedBag);
        context.OnWrite<bool, WorldComponents.IsLoaded>(scratched.Mark);
        context.OnWrite<bool, WorldBackendComponents.IsLoading>(scratched.Mark);
        context.OnClearing(entDisposeTracker.Capture);
        context.OnDisposing(entDisposeTracker.Capture);

        foreach (var component in catalog.Components)
            component.RegisterTracking(context, scratched.Mark);
    }
}
