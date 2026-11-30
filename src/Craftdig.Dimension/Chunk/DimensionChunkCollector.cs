namespace Craftdig;

[Dimension]
public class DimensionChunkCollector(
    AppRenderDistance renderDistance,
    DimensionChunkBag chunkBag,
    DimensionSeerBag seerBag,
    DimensionChunkUnloader chunkUnloader)
{
    public const int ArrivalRadius = 2;

    private readonly Stopwatch watch = new();
    private long index;
    private Vec2i? arrivalChunk;

    public Vec2i? ArrivalChunk { get => arrivalChunk; set => arrivalChunk = value; }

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
        if (arrivalChunk is { } center)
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

            if (delta.X + delta.Y < far + 5)
                return false;
        }

        return true;
    }

    private void Collect(Ent chunk) => chunkUnloader.Unload(chunk.Cloc);
}
