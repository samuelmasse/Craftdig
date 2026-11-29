namespace Craftdig;

[Root]
public class RootBootState(
    RootScope scope,
    InjectorScopeGraph graph,
    RootFiles files,
    RootModFinder modFinder) : State
{
    public override void Load()
    {
        graph.Label(scope, "Craftdig");
        var app = graph.Scope<AppScope>(scope, "Craftdig app")
            .With(new AppFiles(files, []));
        app.Get<AppStart>().Run(modFinder.Find());
    }
}
