namespace Craftdig;

[Player]
public class PlayerLookInput(
    AppControls controls,
    PlayerEnt ent,
    PlayerCamera camera,
    PlayerViewModelAnimation viewModelAnimation)
{
    public void Update()
    {
        var delta = controls.Look.Value;

        if (delta == default)
            return;

        viewModelAnimation.Look(delta);
        camera.Rotate(-delta / 300);
        camera.PreventBackFlipsAndFrontFlips();
        camera.ComputeVectors();

        var lookAt = camera.LookAt.Swizzle();

        if (ent.LookAt != lookAt)
            ent.LookAt = lookAt;
    }
}
