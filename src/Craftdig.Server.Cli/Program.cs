var result = new Cli(args).Run();
if (result != null)
    return result.Value;

using var host = RootHost.Start();
var graph = host.Root.Get<InjectorScopeGraph>();
var files = new RootFiles(host.Root.Get<RootFs>(), [AppContext.BaseDirectory]);
host.Root.Add(files);
var app = graph.Scope<AppScope>(host.Root).With(new AppFiles(files, []));
var mods = host.Root.Get<RootModFinder>().Find();
app.Get<AppServerStart>().Run(mods, new ServerDefaults(), args);
graph.End(app);

return 0;
