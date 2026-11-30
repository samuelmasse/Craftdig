namespace Craftdig;

[WorldLoader]
public class WorldServerLoader(
    WorldEntSyncCatalog catalog,
    WorldEntIdxContext context,
    WorldScratchedBag scratchedBag,
    WorldEntScratched scratched,
    WorldServerEntDisposeTracker entDisposeTracker)
{
    public void Run()
    {
        context.AddBag(scratchedBag);
        context.OnWrite<bool, WorldBackendComponents.IsLoading>(scratched.Mark);
        context.OnClearing(entDisposeTracker.Capture);
        context.OnDisposing(entDisposeTracker.Capture);

        foreach (var component in catalog.Components)
            component.RegisterTracking(context, scratched.Mark);
    }
}
