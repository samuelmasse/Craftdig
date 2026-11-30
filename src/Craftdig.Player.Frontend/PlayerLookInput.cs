namespace Craftdig;

[Player]
public class PlayerLookInput(
    RootMouse mouse,
    PlayerEnt ent,
    PlayerCamera camera,
    PlayerViewModelAnimation viewModelAnimation)
{
    public void Update()
    {
        if (mouse.Delta == default)
            return;

        viewModelAnimation.Look(mouse.Delta);
        camera.Rotate(-mouse.Delta / 300);
        camera.PreventBackFlipsAndFrontFlips();
        camera.ComputeVectors();

        var lookAt = camera.LookAt.Swizzle();

        if (ent.LookAt != lookAt)
            ent.LookAt = lookAt;
    }
}
