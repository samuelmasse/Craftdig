namespace Craftdig;

[Dimension]
public class DimensionChunkStreamer(
    WorldModuleIndices moduleIndices,
    DimensionBlocksRaw blocksRaw,
    DimensionLightStreamer lightStreamer,
    DimensionChunkLightFormat lightFormat)
{
    private readonly EntCompressor compressor = new(moduleIndices, ChunkVolume);

    public bool Stream(NetSocket ns, Vec2i cloc)
    {
        if (!blocksRaw.TryGetChunkBlocks(cloc, out var blocks))
            return false;

        if (!compressor.TryCompress(blocks, out var compressed))
            return false;

        if (!lightStreamer.TryEncode(
            cloc,
            lightFormat.AllSectionsMask,
            true,
            out var lightCommand,
            out var lightData))
            return false;

        ns.Send(new ChunkUpdateCommand() { Cloc = cloc }, compressed);
        ns.Send(lightCommand, lightData);
        return ns.Connected;
    }
}
