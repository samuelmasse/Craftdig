namespace Craftdig;

[Dimension]
public class DimensionRegionThreadTimer(DimensionRegionThreadWorkQueue queue)
{
    private Timer? timer;

    public void Start()
    {
        timer = new((x) => Tick(), null, 0, 500);
    }

    public void Stop()
    {
        if (timer == null)
            return;

        timer.DisposeAsync().AsTask().GetAwaiter().GetResult();
    }

    private void Tick()
    {
        queue.Enqueue(new(default, RegionThreadInputType.Flush, default!, default));
    }
}
