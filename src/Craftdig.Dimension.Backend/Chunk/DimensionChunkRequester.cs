namespace Craftdig;

[Dimension]
public class DimensionChunkRequester(
    DimensionEnt dimension,
    AppRenderDistance renderDistance,
    DimensionSeerBag seerBag,
    DimensionChunks chunks,
    DimensionChunkPending chunkPending,
    DimensionChunkLoader chunkLoader)
{
    private readonly Vec2i arrival = dimension.Arrival.ToLoc().Xy.ToCloc();
    private readonly Stopwatch watch = new();
    private readonly Random rng = new();

    public void Frame()
    {
        int credits = 32 - chunkPending.Count;
        bool next = true;

        watch.Restart();

        while (next && credits > 0 && watch.Elapsed.TotalMilliseconds < 1)
        {
            next = LoadNearestChunk(arrival, DimensionChunkCollector.ArrivalRadius) ||
                (!seerBag.Ents.IsEmpty && LoadNearestChunk(RandomSeerChunkLocation(), renderDistance.Far));
            credits--;
        }
    }

    private Vec2i RandomSeerChunkLocation()
    {
        var seer = seerBag.Ents[rng.Next(seerBag.Ents.Length)];
        return seer.Position.ToLoc().Xy.ToCloc();
    }

    private bool LoadNearestChunk(Vec2i cloc, int radius)
    {
        if (!TryGetNearestUnloadedChunk(cloc, radius, out var nearest))
            return false;

        chunkLoader.Load(nearest);

        return true;
    }

    private bool TryGetNearestUnloadedChunk(Vec2i center, int radius, out Vec2i cloc)
    {
        cloc = default;

        for (int r = 0; r <= radius; r++)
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

                bool Visit(Vec2i delta)
                {
                    return !chunks.TryGet(center + delta, out _) && !chunkPending.Contains(center + delta);
                }
            }
        }

        return false;
    }
}
