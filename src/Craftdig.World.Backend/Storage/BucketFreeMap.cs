namespace Craftdig;

public class BucketFreeMap
{
    private readonly Bucket[] buckets;

    public BucketFreeMap(int levels)
    {
        buckets = new Bucket[levels];

        for (int i = 0; i < levels; i++)
            buckets[i] = new([], []);
    }

    public bool TryTake(int bucket, int offset)
    {
        if (offset < 0)
            return false;

        ref var b = ref buckets[bucket];

        if (offset >= b.Next)
        {
            while (b.Next < offset)
                AddHole(ref b, b.Next++);

            b.Next++;
            return true;
        }

        return RemoveHole(ref b, offset);
    }

    public void Free(int bucket, int offset) => AddHole(ref buckets[bucket], offset);

    public int Alloc(int bucket)
    {
        ref var b = ref buckets[bucket];

        if (b.FreeList.Count == 0)
            return b.Next++;

        int lastIndex = b.FreeList.Count - 1;
        int slot = b.FreeList[lastIndex];
        b.FreeList.RemoveAt(lastIndex);
        b.FreeIndex.Remove(slot);
        return slot;
    }

    private void AddHole(ref Bucket b, int slot)
    {
        if (b.FreeIndex.TryAdd(slot, b.FreeList.Count))
            b.FreeList.Add(slot);
    }

    private bool RemoveHole(ref Bucket b, int slot)
    {
        if (!b.FreeIndex.Remove(slot, out int index))
            return false;

        int lastIndex = b.FreeList.Count - 1;
        int last = b.FreeList[lastIndex];
        b.FreeList.RemoveAt(lastIndex);

        if (index < lastIndex)
        {
            b.FreeList[index] = last;
            b.FreeIndex[last] = index;
        }

        return true;
    }

    private struct Bucket(List<int> freeList, Dictionary<int, int> freeIndex)
    {
        public int Next;
        public List<int> FreeList = freeList;
        public Dictionary<int, int> FreeIndex = freeIndex;
    }
}
