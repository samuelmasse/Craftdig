namespace Craftdig;

[World]
public class WorldMultiplayerSession(
    InjectorScopeGraph graph,
    RootState state,
    ModuleScope module,
    ModuleWorldSession session,
    WorldScope world,
    WorldModuleIndices indices,
    WorldMultiplayerRuntime runtime)
{
    private ViewState active;

    public void Open()
    {
        runtime.Start();
        state.Current = world.New<WorldMultiplayerWaitingState>();
    }

    public bool UpdateView()
    {
        if (!runtime.Connected)
        {
            state.Current = module.New<ModuleMultiplayerDisconnectedState>();
            session.Unload();
            return true;
        }

        if (runtime.PendingArrival is not { } arrival)
            return false;

        if (!indices.Contains(arrival.DimensionIndex) || !indices[arrival.DimensionIndex].IsDimension ||
            arrival.SideLength == 0 || arrival.SideLength % 2 == 0)
        {
            runtime.Disconnect();
            return true;
        }

        OpenView(arrival);
        return true;
    }

    public void Close()
    {
        runtime.Stop();
        CloseView();
        world.Get<WorldEntReplicas>().Clear();
        graph.End(world, ending =>
        {
            var loader = ending.Scope<WorldLoaderScope>();
            loader.Get<WorldFrontendUnloader>().Run();
            loader.Get<WorldUnloader>().Run();
        });
        runtime.ReleaseSocket();
    }

    private void OpenView(BeginTerrainLoadCommand arrival)
    {
        var definition = indices[arrival.DimensionIndex];
        var nextView = graph.Scope<DimensionScope>(world, definition.Name).With(new DimensionEnt(definition));
        graph.Run<DimensionLoaderScope>(nextView, "Dimension load", loader =>
        {
            loader.Get<DimensionLoader>().Run();
            loader.Get<DimensionFrontendLoader>().Run(meshPoolCount: 1);
        });
        var nextPlayer = graph.Scope<PlayerScope>(nextView, "Multiplayer player")
            .With(new PlayerEnt(nextView.Get<DimensionEntArena>().Alloc()))
            .Run(x => x.Bind<PlayerInventoryActions>());
        graph.Run<PlayerLoaderScope>(nextPlayer, "Player load", loader =>
        {
            loader.Get<PlayerLoader>().Run();
            loader.Get<PlayerFrontendLoader>().Run();
        });
        nextView.Get<DimensionChunkReceiverHandlers>().Add(nextView.Get<DimensionChunkFrontendReceiver>().Receive);
        var unload = nextView.Get<DimensionChunkUnloaderHandlers>();
        unload.Add(nextView.Get<DimensionChunkFrontendUnloader>().Unload);
        unload.Add(nextPlayer.Get<PlayerChunkClientUnloader>().Unload);
        nextPlayer.Get<PlayerMetrics>().Start();
        nextPlayer.Get<PlayerDimensionReceivers>().Bind();
        nextPlayer.New<PlayerMultiplayerLoadingState>().Open(new(arrival.CenterCloc, arrival.SideLength));
        CloseView();
        active = new() { View = nextView, Player = nextPlayer };
        runtime.ViewReady();
    }

    private void CloseView()
    {
        if (active.Player == null || active.View == null)
            return;

        active.Player.Get<PlayerMetrics>().Stop();
        active.Player.Get<PlayerEntUpdateQueue>().Clear();
        active.Player.Get<PlayerEntReplicas>().Clear();
        graph.End(active.Player, ending =>
        {
            var loader = ending.Scope<PlayerLoaderScope>();
            loader.Get<PlayerFrontendUnloader>().Run();
            loader.Get<PlayerUnloader>().Run();
        });
        graph.End(active.View, ending =>
        {
            var loader = ending.Scope<DimensionLoaderScope>();
            loader.Get<DimensionFrontendUnloader>().Run();
            loader.Get<DimensionUnloader>().Run();
        });
        active = default;
    }

    private struct ViewState
    {
        public DimensionScope? View;
        public PlayerScope? Player;
    }
}
