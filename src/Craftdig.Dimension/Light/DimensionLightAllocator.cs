namespace Craftdig;

[Dimension]
public class DimensionLightAllocator
{
    private const int PageBits = 8;
    private const int PageSize = 1 << PageBits;
    private const int PageMask = PageSize - 1;

    private readonly Lock gate = new();
    private readonly ConcurrentBag<int> free = [];
    private byte[][] pages = [];
    private int next;

    public int NibbleVolume => SectionVolume / 2;

    public int Alloc(byte uniform)
    {
        if (!free.TryTake(out var index))
            index = Interlocked.Increment(ref next);

        int pageIndex = PageIndex(index);

        if (pageIndex >= Volatile.Read(ref pages).Length)
            EnsurePage(pageIndex);

        var memory = Memory(index);
        memory.Span.Fill((byte)(uniform | (uniform << 4)));
        return index;
    }

    public void Free(int index)
    {
        if (index != 0)
            free.Add(index);
    }

    public Memory<byte> Memory(int index) =>
        Volatile.Read(ref pages)[PageIndex(index)].AsMemory(SubIndex(index) * NibbleVolume, NibbleVolume);

    private void EnsurePage(int pageIndex)
    {
        lock (gate)
        {
            if (pageIndex < pages.Length)
                return;

            int target = Math.Max(pages.Length * 2, pageIndex + 1);
            var nextPages = new byte[target][];
            pages.CopyTo(nextPages);

            for (int i = pages.Length; i < target; i++)
                nextPages[i] = new byte[PageSize * NibbleVolume];

            Volatile.Write(ref pages, nextPages);
        }
    }

    private static int PageIndex(int index) => index >> PageBits;
    private static int SubIndex(int index) => index & PageMask;
}
