namespace Craftdig;

[Dimension]
public class DimensionStationIndex(DimensionEntArena arena, DimensionBlocksRaw blocks)
{
    private readonly Dictionary<Vec3i, EntPtrIdx> stations = [];
    private readonly Dictionary<Vec2i, List<EntPtrIdx>> byChunk = [];
    private readonly HashSet<EntPtrIdx> loadedFurnaces = [];

    public HashSet<EntPtrIdx>.Enumerator Furnaces() => loadedFurnaces.GetEnumerator();
    public EntPtrIdx this[Vec3i loc] => stations[loc];

    public bool TryGet(Vec3i loc, out EntPtrIdx ent) => stations.TryGetValue(loc, out ent);

    public EntPtrIdx GetOrCreate(Vec3i loc, StationKind kind)
    {
        if (TryGet(loc, out var ent))
            return ent;

        ent = arena.Alloc();
        ent.Position = loc;
        ent.StoredStation = kind;
        Track(ent);
        return ent;
    }

    public void Track(EntPtrIdx station)
    {
        var loc = station.Position.ToLoc();
        stations.Add(loc, station);

        if (station.StoredStation != StationKind.Furnace)
            return;

        var cloc = loc.Xy.ToCloc();

        if (!byChunk.TryGetValue(cloc, out var list))
            byChunk.Add(cloc, list = []);

        list.Add(station);

        if (blocks.TryGetChunkBlocks(cloc, out _))
            loadedFurnaces.Add(station);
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

    public void Remove(EntPtrIdx station)
    {
        var loc = station.Position.ToLoc();
        stations.Remove(loc);

        if (station.StoredStation == StationKind.Furnace)
        {
            var cloc = loc.Xy.ToCloc();
            var list = byChunk[cloc];
            list.Remove(station);
            loadedFurnaces.Remove(station);

            if (list.Count == 0)
                byChunk.Remove(cloc);
        }

        station.Dispose();
    }
}
