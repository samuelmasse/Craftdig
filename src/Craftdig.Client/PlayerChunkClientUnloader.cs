namespace Craftdig;

[Player]
public class PlayerChunkClientUnloader(
    WorldSocket socket,
    DimensionBlocksRaw blocksRaw,
    PlayerEntSync entSync)
{
    public void Unload(EntMutIdx ent)
    {
        entSync.ChunkUnloaded(ent.Cloc);
        socket.Send(new ForgetChunkCommand() { Cloc = ent.Cloc });

        if (blocksRaw.TryGetChunkBlocks(ent.Cloc, out var blocks))
            blocks.Fill(default);
    }
}
