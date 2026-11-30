namespace Craftdig;

[Player]
public class PlayerFrontend(
    PlayerEnt ent,
    PlayerMovement movement,
    PlayerConstruction construction,
    PlayerTeleporter teleporter,
    PlayerLookInput lookInput,
    PlayerHotBarInput hotBarInput,
    PlayerFrameUpdates frameUpdates)
{
    public void Tick()
    {
        movement.Tick();
        construction.Tick();
    }

    public void NoTick() => movement.NoTick();

    public void Update(double delta) => frameUpdates.Update(delta);

    public void Input()
    {
        movement.Input();
        lookInput.Update();
        construction.Input();
        hotBarInput.Update();

        if (ent.IsCreativePlayer)
            teleporter.Update();
    }
}
