namespace Craftdig;

[Dimension]
public class DimensionRegionThreadWorkQueue
{
    private readonly SemaphoreSlim semaphore = new(0);
    private readonly ConcurrentQueue<RegionThreadInput> q = [];

    public int Count => q.Count;

    public void WriteSection(Vec3i sloc, ChunkBlocks blocks)
    {
        var section = blocks.ReadSection(sloc.Z, out var uniform);
        Ent[]? copy = null;

        if (!section.IsEmpty)
        {
            copy = ArrayPool<Ent>.Shared.Rent(SectionVolume);
            section.CopyTo(copy);
        }

        Enqueue(new(sloc, RegionThreadInputType.WriteSection, default!, new(uniform, copy)));
    }

    public void Enqueue(RegionThreadInput input)
    {
        q.Enqueue(input);
        semaphore.Release();
    }

    public void Release(int count) => semaphore.Release(count);
    public void Wait() => semaphore.Wait();
    public bool TryDequeue(out RegionThreadInput input) => q.TryDequeue(out input);
    public void Dispose() => semaphore.Dispose();
}
