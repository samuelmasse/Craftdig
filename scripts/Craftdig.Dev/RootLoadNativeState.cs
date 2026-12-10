namespace Craftdig;

[Root]
public class RootLoadNativeState(
    InjectorScopeGraph graph,
    RootFiles files,
    RootDevResources resources,
    RootScope scope) : State
{
    public override void Load()
    {
        // Set CRAFTDIG_DEV_IDENTITY=alice (any 4-35 char alphanumeric name starting with a letter) to
        // connect as a verified dev account with no Google login. Launch several instances with different
        // names and connect each to 127.0.0.1 to test multiple verified accounts. Leave it unset for the
        // usual raw-TCP no-auth development transport.
        string? devIdentity = Environment.GetEnvironmentVariable("CRAFTDIG_DEV_IDENTITY");

        var app = graph.Scope<AppScope>(scope, "Craftdig app")
            .With(new AppFiles(files, [resources.Project("Craftdig")]))
            .With(new AppDevIdentityConfig
            {
                Enabled = devIdentity != null,
                Name = devIdentity
            })
            .With(new AppDevTravel { Enabled = true })
            .With(new AppClientOptions
            {
                AllowRawTcp = true,
                AllowNoAuth = true,
                UseRawTcp = devIdentity == null,
                DefaultNoAuthUser = "testuser",
                NoAuthUser = devIdentity == null ? "testuser" : null
            });
        app.Get<AppStart>().Run([
            resources.Mod<ModuleNativeLoader>(),
            resources.Mod<ModuleNativeBackendLoader>(),
            resources.Mod<ModuleNativeFrontendLoader>()
        ]);
    }
}
