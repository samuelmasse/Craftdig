namespace Craftdig;

[App]
public class AppServerStart(AppScope app, InjectorScopeGraph graph)
{
    public void Run(ReadOnlySpan<ModEntry> mods, ServerDefaults defaults, string[] args)
    {
        var module = graph.Scope<ModuleScope>(app).With(new ModuleMods(mods));
        graph.Run<ModuleLoaderScope>(module, loader => loader.Get<ModuleLoader>().Run());

        var world = graph.Scope<WorldScope>(module);
        var server = graph.Scope<ServerScope>(world).With(defaults);
        server.Get<ServerBoot>().Run(args);
        server.Get<Server>().Run();

        graph.End(server);
        graph.End(world);
        graph.End(module, ending => ending.Scope<ModuleLoaderScope>().Get<ModuleUnloader>().Run());
    }
}
