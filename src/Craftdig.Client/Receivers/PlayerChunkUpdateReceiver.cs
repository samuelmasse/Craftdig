namespace Craftdig;

[Player]
public class PlayerChunkUpdateReceiver(
    WorldModuleIndices moduleIndices,
    DimensionBlocksAllocator blocksAllocator,
    PlayerChunkUpdateQueue chunkUpdateQueue)
{
    private readonly EntDecompressor decompressor = new(moduleIndices);

    public void Receive(ChunkUpdateCommand cmd, ReadOnlySpan<byte> data)
    {
        var blocks = new ChunkBlocks(blocksAllocator);

        if (!decompressor.TryDecompressChunk(data, blocks))
        {
            blocks.Fill(default);
            throw new InvalidDataException($"Chunk update for {cmd.Cloc} has invalid compressed block data.");
        }

        chunkUpdateQueue.Enqueue((cmd.Cloc, blocks));
    }
}
