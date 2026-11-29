namespace Craftdig;

[Dimension]
public class DimensionSingleplayerEnterWorldAction(
    RootState state,
    WorldSingleplayerUnloadAction unload,
    DimensionScope scope,
    InjectorScopeGraph graph)
{
    public void Run(EntMutIdx playerEnt)
    {
        playerEnt.IsLoaded = true;
        var player = graph.Scope<PlayerScope>(scope, "Singleplayer player");
        graph.Run<PlayerLoaderScope>(player, "Player load", loader => loader.Get<PlayerFrontendLoader>().Run(playerEnt));
        unload.Attach(player);
        player.Get<PlayerMetrics>().Start();
        state.Current = player.New<PlayerSingleplayerState>();
    }
}
