namespace Craftdig;

[App]
public class AppLoadIconAction(RootPngs pngs, RootScreen screen, AppFiles files)
{
    public void Run()
    {
        using var stream = files.OpenRead("Textures/Icon.png");
        var image = pngs.Read(stream).FlippedVertically();
        screen.SetIcon((Vec2u)image.Size, image.Pixels.Span);
    }
}
