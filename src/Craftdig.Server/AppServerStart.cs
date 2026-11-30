namespace Craftdig;

[App]
public class AppServerStart(InjectorScopeGraph graph, AppScope app)
{
    public void Run(ReadOnlySpan<ModEntry> mods, ServerDefaults defaults, string[] args)
    {
        graph.Run<AppLoaderScope>(app, "App load", loader => loader.Get<AppLoader>().Run());
        var module = graph.Scope<ModuleScope>(app).With(new ModuleMods(mods));
        graph.Run<ModuleLoaderScope>(module, "Module load", loader => loader.Get<ModuleLoader>().Run());

        var world = graph.Scope<WorldScope>(module);
        var server = graph.Scope<ServerScope>(world).With(defaults);
        server.Get<ServerBoot>().Run(args);
        server.Get<ServerLoadOrCreateMetaAction>().Run();
        graph.Run<ServerLoaderScope>(server, "Server load", loader => loader.Get<ServerLoader>().Run());
        server.Get<ServerTicks>().Join();

        graph.End(server, ending => ending.Scope<ServerLoaderScope>().Get<ServerUnloader>().Run());
        graph.End(world, ending =>
        {
            var loader = ending.Scope<WorldLoaderScope>();
            loader.Get<WorldBackendUnloader>().Run();
            loader.Get<WorldServerUnloader>().Run();
            loader.Get<WorldUnloader>().Run();
        });
        graph.End(module, ending => ending.Scope<ModuleLoaderScope>().Get<ModuleUnloader>().Run());
        graph.End(app, ending => ending.Scope<AppLoaderScope>().Get<AppUnloader>().Run());
    }
}
