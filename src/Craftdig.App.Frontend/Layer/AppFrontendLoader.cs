namespace Craftdig;

[AppLoader]
public class AppFrontendLoader(RootScreen screen, RootControlsToml controls, AppFiles files, AppLoadIconAction loadIcon)
{
    public void Run()
    {
        controls.AddFromFile(files.Resolve("Controls.toml"));
        screen.Title = "Craftdig";
        loadIcon.Run();
        screen.Size = screen.MonitorSize / 4u * 3u;
    }
}
