namespace Craftdig;

public class EntStorage
{
    private readonly SavedComponentSet indexed;
    private readonly WorldComponentWriters writers;
    private readonly EntRegionReader reader;
    private readonly EntRegionStates states;
    private readonly EntPersister persister;
    private readonly EntFlushTimer timer;

    public EntRegionStates States => states;

    public EntStorage(
        Log log,
        WorldEntArena arena,
        SavedComponentSet indexed,
        WorldSavedComponents components,
        BucketLayout buckets,
        Func<Vec2i, string> regionDir,
        Func<EntMutIdx, Vec2i> getRloc,
        Func<EntMutIdx, bool>? tryWriteExternal)
    {
        this.indexed = indexed;
        writers = components.Writers;

        var handles = new TimedRegionFileHandles();
        reader = new(log, arena, indexed, components, buckets, handles);
        states = new(buckets, reader, regionDir);
        var writer = new EntRegionWriter(indexed, components, buckets, handles, states, getRloc, tryWriteExternal);
        persister = new(writer);
        timer = new(handles, persister);
    }

    public EntRegionState EnsureLoaded(Vec2i rloc) => states.EnsureLoaded(rloc);
    public void OnLoaded(Action<EntPtrIdx> handler) => reader.OnLoaded(handler);

    public void Register<T>(EntIdxContext context) where T : IComponentGroup
    {
        context.OnClearing(persister.Erase);
        context.OnDisposing(persister.Erase);
        indexed.AddSaved<T>();

        foreach (int index in indexed.Indices)
            writers[index].Track(context, persister, index);
    }

    public void Start() => timer.Start();
    public void Frame() => persister.Frame();
    public void Stop() => timer.Stop();
}
