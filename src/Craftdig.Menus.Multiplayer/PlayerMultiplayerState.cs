namespace Craftdig;

[Player]
public class PlayerMultiplayerState(
    WorldMultiplayerSession session,
    WorldSocket socket,
    PlayerEnt ent,
    PlayerCamera camera,
    PlayerFrontend player,
    PlayerCommonState commonState,
    PlayerMultiplayerSimulation simulation,
    PlayerMultiplayerOverlay overlay) : State
{
    public override void Load()
    {
        commonState.Load();

        camera.SetLookAt(ent.LookAt.Swizzle());
        var movement = ent.Movement;
        movement.LookAt = ent.LookAt;
        ent.Movement = movement;
        ent.IsSeer = true;
        ent.IsLoaded = true;
        overlay.Attach(commonState.Overlay);
    }

    public override void Unload()
    {
        overlay.Unload();
        commonState.Unload();
    }

    public override void Update(double time)
    {
        if (session.UpdateView())
            return;

        commonState.Update(time);

        if (commonState.CycleDimensionPressed)
            socket.Send<DevCycleDimensionCommand>();

        overlay.Update(commonState.Playing);

        if (commonState.Playing)
            player.Input();
    }

    public override void Frame(double time) =>
        simulation.StepFrame(time, commonState.Playing);

    public override void Render()
    {
        simulation.RenderFrame();
        commonState.Render();
    }

    public override void Draw()
    {
        overlay.Draw(commonState.ShowNameplates);
        commonState.Draw();
    }
}
