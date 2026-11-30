namespace Craftdig;

[Dimension]
public class DimensionSectionRequester(
    AppRenderDistance renderDistance,
    DimensionSeerBag seerBag,
    DimensionChunks chunks,
    DimensionSections sections,
    DimensionSectionLoader sectionLoader)
{
    private readonly Stopwatch watch = new();
    private readonly Random rng = new();

    public void Frame()
    {
        if (seerBag.Ents.IsEmpty)
            return;

        watch.Restart();
        bool next;
        do next = LoadNearestSection(RandomSeerSectionLocation());
        while (next && watch.Elapsed.TotalMilliseconds < 1);
    }

    private Vec3i RandomSeerSectionLocation()
    {
        var seer = seerBag.Ents[rng.Next(seerBag.Ents.Length)];
        return (Vec3i)seer.Position / SectionSize;
    }

    private bool LoadNearestSection(Vec3i sloc)
    {
        if (!TryGetNearestChunkWithUnloadedSections(sloc.Xy, out var cloc))
            return false;

        chunks.TryGet(cloc, out var chunk);

        int sz = 0;
        int closestDistance = int.MaxValue;

        for (uint mask = chunk.Unrendered; mask != 0; mask &= mask - 1)
        {
            int candidate = BitOperations.TrailingZeroCount(mask);
            int distance = Math.Abs(candidate - sloc.Z);

            if (distance >= closestDistance)
                continue;

            sz = candidate;
            closestDistance = distance;
        }

        var nsloc = new Vec3i(chunk.Cloc.X, chunk.Cloc.Y, sz);

        sections.TryGet(nsloc, out var section);
        sectionLoader.Load(section);

        return true;
    }

    private bool TryGetNearestChunkWithUnloadedSections(Vec2i center, out Vec2i cloc)
    {
        cloc = default;

        for (int r = 0; r <= renderDistance.Far; r++)
        {
            for (int dx = -r; dx <= r; dx++)
            {
                int dy = r - Math.Abs(dx);

                if (Visit((dx, dy)))
                {
                    cloc = center + (dx, dy);
                    return true;
                }

                if (Visit((dx, -dy)))
                {
                    cloc = center + (dx, -dy);
                    return true;
                }

                bool Visit(Vec2i delta) =>
                    chunks.TryGet(center + delta, out var chunk) && chunk.IsReadyToRender && chunk.Unrendered != 0;
            }
        }

        return false;
    }
}
