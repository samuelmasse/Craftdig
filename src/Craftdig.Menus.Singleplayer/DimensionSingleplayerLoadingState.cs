namespace Craftdig;

[Dimension]
public class DimensionSingleplayerLoadingState(
    RootState state,
    ModuleTerrainLoadingHost loadingHost,
    WorldTick tick,
    WorldSingleplayerUnloadAction unload,
    WorldSingleplayerSimulation simulation,
    DimensionScope scope,
    DimensionSingleplayerLoadProgress progress) : State
{
    private LoadState data;

    public void Open(EntMutIdx body)
    {
        data.Player = body;
        data.Window = progress.WindowFor(body);
        state.Current = this;
    }

    public override void Load()
    {
        unload.Detach();
        data.Menus = loadingHost.Mount(data.Window, progress.ChunkState);
    }

    public override void Unload() => loadingHost.Unmount(data.Menus);

    public override void Frame(double time)
    {
        for (int i = tick.Update(time); i > 0; i--)
            simulation.Tick();
    }

    public override void Render()
    {
        loadingHost.ClearBackbuffer();
        simulation.Frame(scope);
        progress.Frame(data.Window, data.Player);
    }

    private struct LoadState
    {
        public EntMut Menus;
        public EntMutIdx Player;
        public TerrainLoadWindow Window;
    }
}
