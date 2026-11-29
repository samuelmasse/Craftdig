namespace Craftdig;

[Dimension]
public class DimensionChunkCollector(
    AppRenderDistance renderDistance,
    DimensionChunkBag chunkBag,
    DimensionSeerBag seerBag,
    DimensionChunkUnloader chunkUnloader)
{
    private readonly Stopwatch watch = new();
    private long index;

    public const int ArrivalRadius = 2;
    public Vec2i? ArrivalChunk { get; set; }

    public void Frame()
    {
        var iters = Math.Min(chunkBag.Ents.Length, 200);

        watch.Restart();

        while (watch.Elapsed.TotalMilliseconds < 0.25 && iters > 0)
        {
            var chunk = chunkBag.Ents[(int)(index % chunkBag.Ents.Length)];

            if (ShouldCollect(chunk))
                Collect(chunk);

            index++;
            iters--;
        }
    }

    private bool ShouldCollect(Ent chunk)
    {
        if (ArrivalChunk is { } center)
        {
            var delta = Vec2i.Abs(chunk.Cloc - center);
            if (delta.X + delta.Y <= ArrivalRadius)
                return false;
        }

        var far = renderDistance.Far;

        foreach (var seer in seerBag.Ents)
        {
            var pcloc = seer.Position.ToLoc().Xy.ToCloc();

            var delta = Vec2i.Abs(chunk.Cloc - pcloc);
            var dist = delta.X + delta.Y;
            if (dist < far + 5)
                return false;
        }

        return true;
    }

    private void Collect(Ent chunk) => chunkUnloader.Unload(chunk.Cloc);
}
