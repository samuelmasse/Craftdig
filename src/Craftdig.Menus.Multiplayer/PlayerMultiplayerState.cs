namespace Craftdig;

[Player]
public class PlayerMultiplayerState(
    RootKeyboard keyboard,
    WorldMultiplayerSession session,
    WorldTick tick,
    WorldClock clock,
    DimensionContext context,
    WorldSocket socket,
    PlayerEnt ent,
    PlayerCamera camera,
    PlayerFrontend player,
    PlayerCommonState commonState,
    WorldIdentityCache identityCache,
    PlayerSlowTickReceiver slowTickReceiver,
    PlayerClient client,
    PlayerMultiplayerDebugMenu multiplayerDebugMenu,
    PlayerMultiplayerNameplates nameplates,
    PlayerMultiplayerRosterMenu multiplayerRosterMenu) : State
{
    private int delay;

    public override void Load()
    {
        commonState.Load();

        camera.SetLookAt(ent.LookAt.Swizzle());
        var movement = ent.Movement;
        movement.LookAt = ent.LookAt;
        ent.Movement = movement;
        ent.IsSeer = true;
        ent.IsLoaded = true;
        Node(commonState.Overlay).Mutate(multiplayerDebugMenu.Create);
        Node(commonState.Overlay).Mutate(multiplayerRosterMenu.Create);
    }

    public override void Unload()
    {
        identityCache.SetPlayerListOpen(false);
        commonState.Unload();
    }

    public override void Update(double time)
    {
        if (session.UpdateView())
            return;

        commonState.Update(time);
        if (commonState.CycleDimensionPressed)
            socket.Send<DevCycleDimensionCommand>();

        identityCache.SetPlayerListOpen(commonState.Playing && keyboard.IsKeyDown(Keys.Tab));

        if (commonState.Playing)
            player.Input();
    }

    public override void Frame(double time)
    {
        client.Sync();

        int ticks = Math.Min(tick.Update(time), 8);
        if (ent.IsCreativePlayer && keyboard.IsKeyPressed(Keys.L))
            ticks++;
        if (ent.IsCreativePlayer && keyboard.IsKeyPressed(Keys.K))
            delay++;

        while (delay > 0 && ticks > 0)
        {
            ticks--;
            delay--;
        }

        while (ticks > 0 && slowTickReceiver.ShouldSlowTick())
            ticks--;

        while (ticks > 0)
        {
            clock.Tick();
            if (commonState.Playing)
                player.Tick();
            else player.NoTick();

            client.Stream();
            context.Tick();
            client.Tick();

            ticks--;
        }

        player.Update(time);
    }

    public override void Render()
    {
        client.Frame();
        commonState.Render();
    }

    public override void Draw()
    {
        if (commonState.ShowNameplates)
            nameplates.Draw();

        commonState.Draw();
    }
}
