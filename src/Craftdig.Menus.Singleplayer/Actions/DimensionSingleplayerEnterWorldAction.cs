namespace Craftdig;

[Dimension]
public class DimensionSingleplayerEnterWorldAction(
    InjectorScopeGraph graph,
    RootState state,
    WorldSingleplayerUnloadAction unload,
    DimensionScope scope)
{
    public void Run(EntMutIdx playerEnt)
    {
        playerEnt.IsLoaded = true;
        var player = graph.Scope<PlayerScope>(scope, "Singleplayer player")
            .With(new PlayerEnt(playerEnt))
            .Run(x => x.Bind<PlayerSingleplayerInventoryActions>());
        graph.Run<PlayerLoaderScope>(player, "Player load", loader =>
        {
            loader.Get<PlayerLoader>().Run();
            loader.Get<PlayerFrontendLoader>().Run();
        });
        unload.Attach(player);
        player.Get<PlayerMetrics>().Start();
        state.Current = player.New<PlayerSingleplayerState>();
    }
}
