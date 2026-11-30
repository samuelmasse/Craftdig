namespace Craftdig;

[Player]
public class PlayerMultiplayerLoadingState(
    RootState state,
    ModuleTerrainLoadingHost loadingHost,
    WorldMultiplayerSession session,
    DimensionFrontend dimensionFrontend,
    PlayerScope scope,
    PlayerClient client,
    PlayerMultiplayerLoadProgress progress) : State
{
    private LoadState data;

    public void Open(TerrainLoadWindow arrival)
    {
        data.Window = arrival;
        state.Current = this;
    }

    public override void Load() =>
        data.Menus = loadingHost.Mount(data.Window, progress.ChunkState);

    public override void Unload() => loadingHost.Unmount(data.Menus);

    public override void Frame(double _)
    {
        if (session.UpdateView())
            return;

        client.Sync();

        if (data.Prepared)
            state.Current = scope.New<PlayerMultiplayerState>();
    }

    public override void Render()
    {
        loadingHost.ClearBackbuffer();
        client.Frame();

        if (progress.IsReady(data.Window))
            data.Prepared = client.Prepare();

        dimensionFrontend.Frame();
    }

    private struct LoadState
    {
        public EntMut Menus;
        public TerrainLoadWindow Window;
        public bool Prepared;
    }
}
