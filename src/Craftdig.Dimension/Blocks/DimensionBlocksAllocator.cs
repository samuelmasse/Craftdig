namespace Craftdig;

[Dimension]
public class DimensionBlocksAllocator
{
    private const int PageBits = 8;
    private const int PageSize = 1 << PageBits;
    private const int PageMask = PageSize - 1;

    private readonly Lock gate = new();
    private readonly ConcurrentBag<int> free = [];
    private Ent[][] pages = [];
    private int next;

    public int Alloc()
    {
        if (free.TryTake(out var index))
            return index;

        index = Interlocked.Increment(ref next);
        int pageIndex = PageIndex(index);

        if (pageIndex >= Volatile.Read(ref pages).Length)
            EnsurePage(pageIndex);

        return index;
    }

    public void Free(int index) => free.Add(index);

    public Memory<Ent> Memory(int index) =>
        Volatile.Read(ref pages)[PageIndex(index)].AsMemory(SubIndex(index) * SectionVolume, SectionVolume);

    private void EnsurePage(int pageIndex)
    {
        lock (gate)
        {
            if (pageIndex < pages.Length)
                return;

            int target = Math.Max(pages.Length * 2, pageIndex + 1);
            var nextPages = new Ent[target][];
            pages.CopyTo(nextPages);

            for (int i = pages.Length; i < target; i++)
                nextPages[i] = new Ent[PageSize * SectionVolume];

            Volatile.Write(ref pages, nextPages);
        }
    }

    private static int PageIndex(int index) => index >> PageBits;
    private static int SubIndex(int index) => index & PageMask;
}
