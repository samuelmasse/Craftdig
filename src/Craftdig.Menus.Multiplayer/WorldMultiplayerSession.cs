namespace Craftdig;

[World]
public class WorldMultiplayerSession(
    RootState state,
    InjectorScopeGraph graph,
    ModuleScope module,
    ModuleWorldSession session,
    WorldModuleIndices indices,
    WorldScope world,
    WorldIdentityRefresh identityRefresh,
    WorldPresenceClient presence,
    WorldIdentitySession identity,
    WorldSocket socket,
    WorldSocketLoop transport)
{
    private DimensionScope? view;
    private PlayerScope? player;

    public void Open()
    {
        identityRefresh.Start();
        presence.Start();
        transport.Start();
        socket.Send<SpawnPlayerCommand>();
        state.Current = world.New<WorldMultiplayerWaitingState>();
    }

    public bool UpdateView()
    {
        if (!socket.Connected)
        {
            state.Current = module.New<ModuleMultiplayerDisconnectedState>();
            session.Unload();
            return true;
        }

        if (transport.PendingArrival is not { } arrival)
            return false;

        if (!indices.Contains(arrival.DimensionIndex) || !indices[arrival.DimensionIndex].IsDimension ||
            arrival.SideLength == 0 || arrival.SideLength % 2 == 0)
        {
            socket.Disconnect();
            return true;
        }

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
        nextPlayer.Get<PlayerDimensionReceivers>().Bind();
        nextPlayer.New<PlayerMultiplayerLoadingState>().Open(new(arrival.CenterCloc, arrival.SideLength));
        CloseView();
        view = nextView;
        player = nextPlayer;
        transport.ViewReady();
        return true;
    }

    public void Close()
    {
        presence.Stop();
        identityRefresh.Stop();
        transport.Stop();
        identity.Dispose();
        CloseView();
        graph.End(world, ending =>
        {
            var loader = ending.Scope<WorldLoaderScope>();
            loader.Get<WorldFrontendUnloader>().Run();
            loader.Get<WorldUnloader>().Run();
        });
        socket.ReleaseState();
    }

    private void CloseView()
    {
        if (player == null || view == null)
            return;

        player.Get<PlayerEntUpdateQueue>().Clear();
        player.Get<PlayerEntReplicas>().Clear();
        graph.End(player, ending =>
        {
            var loader = ending.Scope<PlayerLoaderScope>();
            loader.Get<PlayerFrontendUnloader>().Run();
            loader.Get<PlayerUnloader>().Run();
        });
        graph.End(view, ending =>
        {
            var loader = ending.Scope<DimensionLoaderScope>();
            loader.Get<DimensionFrontendUnloader>().Run();
            loader.Get<DimensionUnloader>().Run();
        });
        player = null;
        view = null;
    }
}
