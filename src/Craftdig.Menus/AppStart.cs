namespace Craftdig;

[App]
public class AppStart(
    RootState state,
    RootScripts scripts,
    RootScreen screen,
    RootControlsToml controlsToml,
    RootUi ui,
    AppMenuVisibility menus,
    RootUnload unload,
    AppScope scope,
    InjectorScopeGraph graph,
    AppFiles files,
    AppLoadIconAction loadIconAction,
    AppTooltipMenu tooltipMenu,
    AppZoomMenu zoomMenu,
    AppFpsMenu fpsMenu)
{
    public void Run(ReadOnlySpan<ModEntry> mods)
    {
        LoadApp();
        LoadModule(mods);
    }

    private void LoadApp()
    {
        scripts.Add(scope.Get<AppScript>());
        controlsToml.AddFromFile(files.Resolve("Controls.toml"));
        screen.Title = "Craftdig";
        loadIconAction.Run();
        screen.Size = screen.MonitorSize / 4u * 3u;

        Node(menus.Root)
            .OrderValueV(2)
            .Mutate(tooltipMenu.Create);
        Node(menus.Root)
            .OrderValueV(5)
            .Mutate(zoomMenu.Create);
        Node(menus.Root)
            .OrderValueV(5)
            .Mutate(fpsMenu.Create);

        unload.Add(() => graph.End(scope, app =>
        {
            NodesRemove(ui.Default.Root, menus.Root);
            app.Scope<AppLoaderScope>().Get<AppFrontendUnloader>().Run();
        }));
    }

    private void LoadModule(ReadOnlySpan<ModEntry> mods)
    {
        var module = graph.Scope<ModuleScope>(scope, "Craftdig module")
            .With(new ModuleMods(mods));
        var returnToMenu = new ModuleReturnToMenu(() =>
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
