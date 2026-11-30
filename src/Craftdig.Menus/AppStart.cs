namespace Craftdig;

[App]
public class AppStart(
    InjectorScopeGraph graph,
    RootState state,
    RootScripts scripts,
    RootUi ui,
    RootUnload unload,
    AppScope scope,
    AppMenuVisibility menus,
    AppOverlayMenus overlayMenus)
{
    public void Run(ReadOnlySpan<ModEntry> mods)
    {
        LoadApp();
        LoadModule(mods);
    }

    private void LoadApp()
    {
        scripts.Add(scope.Get<AppScript>());
        graph.Run<AppLoaderScope>(scope, "App load", loader =>
        {
            loader.Get<AppLoader>().Run();
            loader.Get<AppFrontendLoader>().Run();
        });

        overlayMenus.Attach(menus.Root);

        unload.Add(() => graph.End(scope, app =>
        {
            NodesRemove(ui.Default.Root, menus.Root);
            var loader = app.Scope<AppLoaderScope>();
            loader.Get<AppFrontendUnloader>().Run();
            loader.Get<AppUnloader>().Run();
        }));
    }

    private void LoadModule(ReadOnlySpan<ModEntry> mods)
    {
        var module = graph.Scope<ModuleScope>(scope, "Craftdig module")
            .With(new ModuleMods(mods));
        var returnToMenu = new ModuleReturnToMenuAction(() =>
        {
            state.Current = module.New<ModuleMenuState>();
            module.Get<ModuleWorldSession>().Unload();
        });
        module.Add(returnToMenu);
        var menuUnload = module.Get<ModuleMenuUnload>();
        menuUnload.Add(module.Get<ModuleWorldSession>().Unload);
        unload.Add(() =>
        {
            menuUnload.Run();
            graph.End(module, ending =>
            {
                var loader = ending.Scope<ModuleLoaderScope>();
                loader.Get<ModuleFrontendUnloader>().Run();
                loader.Get<ModuleUnloader>().Run();
            });
        });

        graph.Run<ModuleLoaderScope>(module, "Module load", loader =>
        {
            loader.Get<ModuleLoader>().Run();
            loader.Get<ModuleFrontendLoader>().Run();
        });
        returnToMenu.Run();
    }
}
