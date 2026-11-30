namespace Craftdig;

[PlayerLoader]
public class PlayerFrontendUnloader(PlayerGl gl)
{
    public void Run() => gl.Dispose();
}
