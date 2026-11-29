namespace Craftdig;

[Dimension]
public class DimensionSingleplayerLoadingState(
    RootState state,
    RootBackbuffer backbuffer,
    AppMenuVisibility visibility,
    AppRenderDistance distance,
    AppTerrainLoadingMenu menu,
    WorldSingleplayerUnloadAction unload,
    WorldSingleplayerSimulation simulation,
    WorldTick tick,
    DimensionScope scope,
    DimensionSingleplayerEnterWorldAction enter,
    DimensionChunks chunks,
    DimensionChunkPending pending,
    DimensionFrontend frontend,
    DimensionContext context) : State
{
    private EntMut root;
    private EntMutIdx player;
    private TerrainLoadWindow window;

    public void Open(EntMutIdx body)
    {
        player = body;
        int radius = Math.Min(10, distance.Far / 2);
        window = new(body.Position.ToLoc().Xy.ToCloc(), radius * 2 + 1);
        state.Current = this;
    }

    public override void Load()
    {
        unload.Detach();
        root = Node(visibility.Root);
        menu.Create(root, window, ChunkState);
    }

    public override void Unload() => NodesRemove(visibility.Root, root);

    public override void Update(double time)
    {
        for (int i = tick.Update(time); i > 0; i--)
            simulation.Tick();
    }

    public override void Render()
    {
        backbuffer.Clear();
        simulation.Frame(scope);
        frontend.Frame();
        context.Frame();

        for (int i = 0; i < window.Count; i++)
            if (!chunks.Contains(window[i]))
                return;
        enter.Run(player);
    }

    private TerrainChunkLoadingState ChunkState(Vec2i cloc) => chunks.Contains(cloc)
        ? TerrainChunkLoadingState.Ready
        : pending.Contains(cloc) ? TerrainChunkLoadingState.Pending : TerrainChunkLoadingState.Missing;
}
