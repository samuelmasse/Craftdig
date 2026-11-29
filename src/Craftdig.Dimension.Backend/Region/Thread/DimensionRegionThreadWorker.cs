namespace Craftdig;

[Dimension]
public class DimensionRegionThreadWorker(
    DimensionRegionThreadStates states,
    DimensionRegionCheckpoints checkpoints,
    DimensionRegionWriter writer,
    DimensionRegionThreadChunkReader reader,
    DimensionRegionThreadOutputBag output)
{
    public void Flush()
    {
        checkpoints.Commit();
        states.Drain();
    }

    public void Work(RegionThreadInput input)
    {
        if (input.Type == RegionThreadInputType.Flush)
            Flush();
        else if (input.Type == RegionThreadInputType.WriteSection)
            writer.Write(input.Section, input.Sloc);
        else if (input.Type == RegionThreadInputType.ReadChunk)
        {
            uint missing = reader.Read(input.Blocks, input.Sloc.Xy);
            output.Add(new(input, missing));
        }
        else if (input.Type == RegionThreadInputType.DisposeChunk)
            input.Blocks.Fill(default);
    }
}
