namespace Craftdig;

public class RegionState(string dir, Vec2i rloc, int levels)
{
    private readonly Vec3i origin = new(rloc.X << RegionBits, rloc.Y << RegionBits, 0);
    private readonly BucketFiles files = new(Path.Join(dir, $"{rloc.X},{rloc.Y}"), levels);
    private readonly BucketFreeMap freeMap = new(levels);
    private readonly RegionIndex index = new();
    private readonly Dictionary<int, RegionIndexEntry> replaced = [];
    private readonly HashSet<byte> dirtyBuckets = [];

    public Vec3i Origin => origin;
    public BucketFiles Files => files;
    public BucketFreeMap FreeMap => freeMap;
    public RegionIndex Index => index;
    public Dictionary<int, RegionIndexEntry> Replaced => replaced;
    public HashSet<byte> DirtyBuckets => dirtyBuckets;
}
