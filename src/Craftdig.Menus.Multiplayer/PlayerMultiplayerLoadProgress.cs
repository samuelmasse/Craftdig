namespace Craftdig;

[Player]
public class PlayerMultiplayerLoadProgress(
    PlayerEntSync entSync,
    PlayerChunks chunks)
{
    public bool IsReady(TerrainLoadWindow window)
    {
        if (!entSync.OwnerReady)
            return false;

        for (int i = 0; i < window.Count; i++)
        {
            if (!chunks.IsReady(window[i]))
                return false;
        }

        return true;
    }

    public TerrainChunkLoadingState ChunkState(Vec2i cloc)
    {
        if (chunks.IsReady(cloc))
            return TerrainChunkLoadingState.Ready;
        if (chunks.IsPending(cloc))
            return TerrainChunkLoadingState.Pending;
        return TerrainChunkLoadingState.Missing;
    }
}
