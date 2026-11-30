namespace Craftdig;

[Module]
public class ModuleMultiplayerJoinAction(InjectorScopeGraph graph, ModuleScope module, ModuleWorldSession session)
{
    public void Run(WorldSocket socket, WorldIdentitySession identity)
    {
        socket.Tag = "sc";
        var world = graph.Scope<WorldScope>(module, "Remote world").With(socket).With(identity);
        graph.Run<WorldLoaderScope>(world, "World load", loader =>
        {
            loader.Get<WorldLoader>().Run();
            loader.Get<WorldFrontendLoader>().Run();
        });
        var connection = world.Get<WorldMultiplayerSession>();
        session.Load(connection.Close);
        connection.Open();
    }
}
