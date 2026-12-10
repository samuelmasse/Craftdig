namespace Craftdig;

[Dimension]
public class DimensionStationIndex(Log log, DimensionEntArena arena, DimensionBlocksRaw blocks)
{
    private readonly Dictionary<EntMutIdx, EntPtrIdx> allocations = [];
    private readonly Dictionary<Vec3i, EntMutIdx> stations = [];
    private readonly Dictionary<Vec2i, List<EntMutIdx>> byChunk = [];
    private readonly HashSet<EntMutIdx> loadedFurnaces = [];

    public Dictionary<Vec3i, EntMutIdx>.ValueCollection All => stations.Values;
    public EntMutIdx this[Vec3i loc] => stations[loc];

    public HashSet<EntMutIdx>.Enumerator Furnaces() => loadedFurnaces.GetEnumerator();

    public bool TryGet(Vec3i loc, out EntMutIdx ent) => stations.TryGetValue(loc, out ent);

    public EntMutIdx GetOrCreate(Vec3i loc, StationKind kind)
    {
        if (TryGet(loc, out var ent))
            return ent;

        var allocated = arena.Alloc();
        allocations.Add(allocated, allocated);
        allocated.Position = loc;
        allocated.StoredStation = kind;
        return allocated;
    }

    public void TrackAllocation(EntPtrIdx station) => allocations[station] = station;

    public void Dispose(EntMutIdx station) => allocations[station].Dispose();

    public void Untrack(EntMutIdx station) => allocations.Remove(station);

    public void UpdatePosition(EntMutIdx ent, in EntChange<Vec3d> change)
    {
        var kind = ent.StoredStation;

        if (kind == StationKind.None)
            return;

        if (change.WasPresent)
            UntrackStation(ent, change.Before.ToLoc(), kind);

        if (change.IsPresent)
            TrackStation(ent, change.After.ToLoc(), kind);
    }

    public void UpdateStation(EntMutIdx ent, in EntChange<StationKind> change)
    {
        if (!ent.Has<Vec3d, DimensionComponents.Position>())
            return;

        var loc = ent.Position.ToLoc();

        if (change.Before != StationKind.None)
            UntrackStation(ent, loc, change.Before);

        if (change.After != StationKind.None)
            TrackStation(ent, loc, change.After);
    }

    public void Remove(EntMutIdx ent)
    {
        if (ent.StoredStation != StationKind.None && ent.Has<Vec3d, DimensionComponents.Position>())
            UntrackStation(ent, ent.Position.ToLoc(), ent.StoredStation);
    }

    public void LoadChunk(EntMutIdx chunk)
    {
        if (byChunk.TryGetValue(chunk.Cloc, out var list))
        {
            foreach (var furnace in list)
                loadedFurnaces.Add(furnace);
        }
    }

    public void UnloadChunk(EntMutIdx chunk)
    {
        if (byChunk.TryGetValue(chunk.Cloc, out var list))
        {
            foreach (var furnace in list)
                loadedFurnaces.Remove(furnace);
        }
    }

    private void TrackStation(EntMutIdx station, Vec3i loc, StationKind kind)
    {
        if (!stations.TryAdd(loc, station))
        {
            if (stations[loc] != station)
                log.Warn("Ignoring duplicate station Ent {0} at {1}", station.Id, loc);

            return;
        }

        if (kind != StationKind.Furnace)
            return;

        var cloc = loc.Xy.ToCloc();

        if (!byChunk.TryGetValue(cloc, out var list))
            byChunk.Add(cloc, list = []);

        list.Add(station);

        if (blocks.TryGetChunkBlocks(cloc, out _))
            loadedFurnaces.Add(station);
    }

    private void UntrackStation(EntMutIdx station, Vec3i loc, StationKind kind)
    {
        if (!stations.TryGetValue(loc, out var existing) || existing != station)
            return;

        stations.Remove(loc);

        if (kind != StationKind.Furnace)
            return;

        var cloc = loc.Xy.ToCloc();

        if (byChunk.TryGetValue(cloc, out var list))
        {
            list.Remove(station);

            if (list.Count == 0)
                byChunk.Remove(cloc);
        }

        loadedFurnaces.Remove(station);
    }
}
