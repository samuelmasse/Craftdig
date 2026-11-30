namespace Craftdig;

[Player]
public class PlayerFrameUpdates(
    DimensionBlockParticles blockParticles,
    PlayerFov fov,
    PlayerCrouch crouch,
    PlayerViewModelAnimation viewModelAnimation)
{
    public void Update(double delta)
    {
        blockParticles.Update(delta);
        fov.Update(delta);
        crouch.Update(delta);
        viewModelAnimation.Update(delta);
    }
}
