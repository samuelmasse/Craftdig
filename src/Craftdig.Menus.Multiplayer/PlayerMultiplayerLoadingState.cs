namespace Craftdig;

[Player]
public class PlayerMultiplayerLoadingState(
    RootState state,
    AppMenuVisibility visibility,
    RootBackbuffer backbuffer,
    WorldMultiplayerSession session,
    DimensionFrontend dimensionFrontend,
    PlayerScope scope,
    PlayerClient client,
    PlayerEntSync entSync,
    PlayerChunks chunks,
    ModuleMainBackgroundMenu mainBackgroundMenu,
    AppTerrainLoadingMenu terrainLoadingMenu) : State
{
    private readonly EntMut menus = Node(visibility.Root);
    private TerrainLoadWindow window;
    private bool prepared;

    public void Open(TerrainLoadWindow arrival)
    {
        window = arrival;
        state.Current = this;
    }

    public override void Load()
    {
        menus.Mutate().StackRootV(menus);
        PushMenu(menus, root => terrainLoadingMenu.Create(root, window, ChunkState), mainBackgroundMenu.Create);
    }

    public override void Unload() => NodesRemove(visibility.Root, menus);

    public override void Frame(double _)
    {
        if (session.UpdateView())
            return;

        client.Sync();
        if (prepared)
            state.Current = scope.New<PlayerMultiplayerState>();
    }

    public override void Render()
    {
        backbuffer.Clear();
        client.Frame();

        if (entSync.OwnerReady && TerrainReady())
            prepared = client.Prepare();

        dimensionFrontend.Frame();
    }

    private bool TerrainReady()
    {
        for (int i = 0; i < window.Count; i++)
            if (!chunks.IsReady(window[i]))
                return false;
        return true;
    }

    private TerrainChunkLoadingState ChunkState(Vec2i cloc)
    {
        if (chunks.IsReady(cloc))
            return TerrainChunkLoadingState.Ready;
        if (chunks.IsPending(cloc))
            return TerrainChunkLoadingState.Pending;
        return TerrainChunkLoadingState.Missing;
    }
}
