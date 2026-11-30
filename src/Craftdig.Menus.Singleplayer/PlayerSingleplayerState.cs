namespace Craftdig;

[Player]
public class PlayerSingleplayerState(
    PlayerEnt ent,
    PlayerCamera camera,
    PlayerFrontend player,
    PlayerCommonState commonState,
    PlayerSingleplayerSession session,
    PlayerSingleplayerTravel travel) : State
{
    public override void Load()
    {
        camera.SetLookAt(ent.LookAt.Swizzle());
        commonState.Load();
    }

    public override void Unload()
    {
        session.Unload(travel.Traveling);
        commonState.Unload();
    }

    public override void Update(double time)
    {
        commonState.Update(time);

        if (commonState.Paused)
            return;

        if (commonState.Playing)
            player.Input();

        if (commonState.CycleDimensionPressed)
            travel.Request();
    }

    public override void Frame(double time)
    {
        if (commonState.Paused)
            return;

        session.StepTicks(time, commonState.Playing);
        player.Update(time);
        travel.Update();
    }

    public override void Render()
    {
        session.RenderFrame();
        commonState.Render();
    }

    public override void Draw() => commonState.Draw();
}
