namespace Craftdig;

public readonly struct ChunkRigidSet(HashSet<EntMutIdx> set)
{
    public HashSet<EntMutIdx>.Enumerator GetEnumerator() => set.GetEnumerator();
}
