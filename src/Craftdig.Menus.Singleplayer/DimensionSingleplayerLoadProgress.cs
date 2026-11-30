namespace Craftdig;

[Dimension]
public class DimensionSingleplayerLoadProgress(
    AppRenderDistance distance,
    DimensionChunks chunks,
    DimensionChunkPending pending,
    DimensionFrontend frontend,
    DimensionContext context,
    DimensionSingleplayerEnterWorldAction enter)
{
    public TerrainLoadWindow WindowFor(EntMutIdx body)
    {
        int radius = Math.Min(10, distance.Far / 2);
        return new(body.Position.ToLoc().Xy.ToCloc(), radius * 2 + 1);
    }

    public TerrainChunkLoadingState ChunkState(Vec2i cloc) => chunks.Contains(cloc)
        ? TerrainChunkLoadingState.Ready
        : pending.Contains(cloc) ? TerrainChunkLoadingState.Pending : TerrainChunkLoadingState.Missing;

    public void Frame(TerrainLoadWindow window, EntMutIdx player)
    {
        frontend.Frame();
        context.Frame();

        for (int i = 0; i < window.Count; i++)
        {
            if (!chunks.Contains(window[i]))
                return;
        }

        enter.Run(player);
    }
}
