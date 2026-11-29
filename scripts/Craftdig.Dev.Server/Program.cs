using var host = RootHost.Start();
var graph = host.Root.Get<InjectorScopeGraph>();
var resources = host.Root.Get<RootDevResources>();
var files = new RootFiles(host.Root.Get<RootFs>(), [AppContext.BaseDirectory]);
host.Root.Add(files);
var app = graph.Scope<AppScope>(host.Root).With(new AppFiles(files, [resources.Project("Craftdig.Server.Cli")]));
// Trust the local dev issuer key so clients launched with CRAFTDIG_DEV_IDENTITY connect as verified
// accounts without Google. Dev-only; a production server never sets this and trusts craftdig.io.
app.Add(new AppDevIdentityConfig() { Enabled = true });

app.Get<AppServerStart>().Run(
    [resources.Mod<ModuleNativeLoader>(), resources.Mod<ModuleNativeBackendLoader>()],
    new ServerDefaults { EnableDevTravel = true, NoAuth = true, EnableRawTcp = true },
    [
        "--RootPath", Path.Join(AppContext.BaseDirectory, "Data"),
        "--LogLevel", "Trace",
        "--PublicServer", "true",
        "--PublicServerContexts:0", "127.0.0.1:36676"
    ]);
graph.End(app);
