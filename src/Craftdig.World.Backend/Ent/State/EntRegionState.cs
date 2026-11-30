namespace Craftdig;

public class EntRegionState(string dir, Vec2i rloc, int levels)
{
    private readonly Vec2i rloc = rloc;
    private readonly BucketFiles files = new(dir, levels);
    private readonly BucketFreeMap freeMap = new(levels);
    private readonly HashSet<EntMutIdx> ents = [];

    public Vec2i Rloc => rloc;
    public BucketFiles Files => files;
    public BucketFreeMap FreeMap => freeMap;
    public HashSet<EntMutIdx> Ents => ents;
}
