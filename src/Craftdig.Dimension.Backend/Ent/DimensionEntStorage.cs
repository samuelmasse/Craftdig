namespace Craftdig;

[Dimension]
public class DimensionEntStorage
{
    private readonly EntStorage storage;

    public DimensionEntStorage(
        Log log,
        WorldSavedComponents components,
        WorldEntRegionBuckets buckets,
        DimensionPaths paths,
        DimensionEntArena arena,
        DimensionIndexedComponentsMut indexed,
        DimensionPlayerRecords players)
    {
        storage = new(
            log,
            arena,
            indexed.Set,
            components,
            buckets,
            rloc => Path.Join(paths.Ents, $"{rloc.X},{rloc.Y}"),
            ent => ent.Position.ToLoc().Xy.ToCloc().ToRloc(),
            ent => WritePlayer(players, ent));
    }

    public EntRegionState EnsureLoaded(Vec2i rloc) => storage.EnsureLoaded(rloc);
    public void OnLoaded(Action<EntPtrIdx> handler) => storage.OnLoaded(handler);
    public void Register(DimensionEntIdxContext context) => storage.Register<DimensionComponents>(context);
    public void Start() => storage.Start();
    public void Frame() => storage.Frame();
    public void Stop() => storage.Stop();

    private bool WritePlayer(DimensionPlayerRecords players, EntMutIdx ent)
    {
        if (!ent.IsPlayer)
            return false;

        players.Schedule(ent);
        return true;
    }
}
