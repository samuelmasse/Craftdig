namespace Craftdig;

[PlayerLoader]
public class PlayerFrontendUnloader(PlayerGl gl, PlayerRigidRenderer rigidRenderer)
{
    public void Run()
    {
        rigidRenderer.Free();
        gl.Dispose();
    }
}
