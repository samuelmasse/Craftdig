namespace Craftdig;

[World]
public class WorldEntStorage
{
    private readonly EntStorage storage;

    public EntRegionStates States => storage.States;

    public WorldEntStorage(
        Log log,
        WorldPaths paths,
        WorldEntArena arena,
        WorldIndexedComponentsMut indexed,
        WorldSavedComponents components,
        WorldEntRegionBuckets buckets)
    {
        string dir = Path.Join(paths.Ents, "World");
        storage = new(log, arena, indexed.Set, components, buckets, _ => dir, _ => default, null);
    }

    public void Register(WorldEntIdxContext context) => storage.Register<WorldComponents>(context);
    public void Start() => storage.Start();
    public void Frame() => storage.Frame();
    public void Stop() => storage.Stop();
}
