namespace Craftdig;

[Dimension]
public class DimensionSectionStreamer(WorldModuleIndices moduleIndices)
{
    private readonly EntCompressor compressor = new(moduleIndices, SectionVolume);

    public bool TryCommand(Vec3i sloc, ChunkBlocks blocks, out SectionUpdateCommand cmd, out ReadOnlySpan<byte> compressed)
    {
        cmd = new SectionUpdateCommand() { Sloc = sloc };
        return compressor.TryCompress(blocks.Slice(sloc.Z), out compressed);
    }
}
