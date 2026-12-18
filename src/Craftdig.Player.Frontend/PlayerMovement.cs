namespace Craftdig;

[Player]
public class PlayerMovement(
    AppControls controls,
    PlayerCamera camera,
    PlayerEnt ent)
{
    private ForwardTapState forwardTap = new() { Watch = Stopwatch.StartNew() };

    public void Input()
    {
        var movement = ent.Movement;
        var forwardHeld = -controls.Move.Value.Y > 0.5f;

        if (IsForwardDoubleTapped(forwardHeld) || (forwardHeld && controls.Sprint.WasPressed))
            movement.Sprint = MovementAction.Start;

        if (ent.IsCreativePlayer && controls.Jump.WasDoubleTapped)
            movement.Fly = MovementAction.Toggle;

        ent.Movement = movement;
    }

    public void Tick()
    {
        var movement = ent.Movement;
        movement.Crouch = controls.Crouch.IsDown;

        if (controls.FlyUp.IsDown)
            movement.FlyUp = true;
        if (controls.FlyDown.IsDown)
            movement.FlyDown = true;
        if (controls.Jump.IsDown)
            movement.Jump = true;

        var move = controls.Move.Value;
        var forward = -move.Y;
        var strafe = move.X;

        if (forward > 0.01f)
        {
            if (controls.Sprint.IsDown)
                movement.Sprint = MovementAction.Start;
        }
        else movement.Sprint = MovementAction.Stop;

        var mov = (camera.Front * forward) + (camera.Right * strafe);
        movement.Vector += (Vec3)mov.Swizzle();
        movement.LookAt = ent.LookAt;

        ent.Movement = movement;
    }

    public void NoTick()
    {
        var movement = ent.Movement;
        movement.Sprint = MovementAction.Stop;
        movement.Crouch = false;
        movement.LookAt = ent.LookAt;
        ent.Movement = movement;
    }

    private bool IsForwardDoubleTapped(bool forwardHeld)
    {
        var pressed = forwardHeld && !forwardTap.WasForward;
        forwardTap.WasForward = forwardHeld;

        if (!pressed)
            return false;

        var now = forwardTap.Watch.Elapsed.TotalMilliseconds;
        var windowMs = controls.Jump.Definition.Options.DoubleTapWindowSeconds * 1000.0;

        if (forwardTap.LastTapMs > 0 && now - forwardTap.LastTapMs < windowMs)
        {
            forwardTap.LastTapMs = 0;
            return true;
        }

        forwardTap.LastTapMs = now;
        return false;
    }

    private struct ForwardTapState
    {
        public Stopwatch Watch;
        public double LastTapMs;
        public bool WasForward;
    }
}
