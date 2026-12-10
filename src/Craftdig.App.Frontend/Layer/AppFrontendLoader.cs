namespace Craftdig;

[AppLoader]
public class AppFrontendLoader(RootScreen screen, RootControlsToml controls, AppFiles files)
{
    public void Run()
    {
        controls.AddFromFile(files.Resolve("Controls.toml"));
        screen.Size = screen.MonitorSize / 4u * 3u;
    }
}
