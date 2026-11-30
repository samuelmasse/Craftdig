namespace Craftdig;

public class EntRegionStates(BucketLayout buckets, EntRegionReader regionReader, Func<Vec2i, string> regionDir)
{
    private readonly Dictionary<Vec2i, EntRegionState> dict = [];

    public EntRegionState this[Vec2i rloc] => EnsureLoaded(rloc);

    public EntRegionState EnsureLoaded(Vec2i rloc)
    {
        if (!dict.TryGetValue(rloc, out var state))
        {
            state = New(rloc);
            dict.Add(rloc, state);
        }

        return state;
    }

    private EntRegionState New(Vec2i rloc)
    {
        var state = new EntRegionState(regionDir(rloc), rloc, buckets.Count);
        regionReader.ReadEntsFromRegion(state);
        return state;
    }
}
