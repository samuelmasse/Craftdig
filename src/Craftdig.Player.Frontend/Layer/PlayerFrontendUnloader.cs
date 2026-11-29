namespace Craftdig;

[PlayerLoader]
public class PlayerFrontendUnloader(Log log, DimensionEnt dimension, PlayerGl gl)
{
    public void Run()
    {
        gl.Dispose();
        log.Info("Player unloaded from {0}", dimension.Name);
    }
}
