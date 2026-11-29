namespace Craftdig;

[AppLoader]
public class AppFrontendUnloader(AppGl gl)
{
    public void Run() => gl.Dispose();
}
