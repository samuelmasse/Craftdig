namespace Craftdig;

[Dimension]
public class DimensionChunkBackend(
    DimensionEnt dimension,
    DimensionChunkCollector collector,
    DimensionChunkRequester chunkRequester,
    DimensionChunkReceiver chunkReceiver,
    DimensionRegionReceiver regionReceiver,
    DimensionRegionInvalidation regionInvalidation,
    DimensionChunkThreads chunkThreads,
    DimensionRegionThread regionThread)
{
    public void Start()
    {
        collector.ArrivalChunk = dimension.Arrival.ToLoc().Xy.ToCloc();
        chunkThreads.Start();
        regionThread.Start();
    }

    public void Frame()
    {
        regionInvalidation.Frame();
        chunkRequester.Frame();
        chunkReceiver.Frame();
        regionReceiver.Frame();
    }

    public void Stop()
    {
        chunkThreads.Stop();
        regionInvalidation.Drain();
        regionThread.Stop();
    }
}
