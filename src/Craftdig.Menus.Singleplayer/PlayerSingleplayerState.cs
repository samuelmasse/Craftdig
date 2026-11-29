namespace Craftdig;

[Player]
public class PlayerSingleplayerState(
    WorldTick tick,
    WorldSingleplayerSimulation simulation,
    WorldDimensions dimensions,
    DimensionEnt dimension,
    DimensionScope scope,
    DimensionInventoryBackend inventory,
    PlayerMetrics playerMetrics,
    PlayerFrontend player,
    PlayerInventoryActions inventoryActions,
    PlayerEnt ent,
    PlayerCamera camera,
    PlayerCommonState commonState,
    PlayerScreenshot screenshot) : State
{
    private bool traveling;
    private bool travelRequested;

    public override void Load()
    {
        camera.SetLookAt(ent.LookAt.Swizzle());
        inventoryActions.LocalApply = operation => inventory.Apply(ent, operation);

        commonState.Load();
    }

    public override void Unload()
    {
        if (!traveling)
            inventory.Close(ent);

        inventoryActions.LocalApply = null;

        if (!traveling)
            screenshot.Run();
        commonState.Unload();
    }

    public override void Update(double time)
    {
        commonState.Update(time);

        if (commonState.Paused)
            return;

        for (int ticks = tick.Update(time); ticks > 0; ticks--)
        {
            if (commonState.Playing)
                player.Tick();
            else player.NoTick();

            playerMetrics.TickMetric.Start();
            simulation.Tick();
            playerMetrics.TickMetric.End();
        }

        player.Update(time);
        if (commonState.Playing)
            player.Input();

        if (commonState.CycleDimensionPressed)
            travelRequested = dimension.NextDevDimension != default;
        if (travelRequested)
            Travel();
    }

    private void Travel()
    {
        var next = dimension.NextDevDimension;
        var target = dimensions.Get(next);
        if (!target.Get<DimensionPlayerTravel>().ArrivalLoaded)
            return;

        travelRequested = false;
        if (dimensions.TryMovePlayer(ent.Id, dimension, next, out var body))
        {
            traveling = true;
            target.New<DimensionSingleplayerLoadingState>().Open(body);
        }
    }

    public override void Render()
    {
        simulation.Frame(scope);
        commonState.Render();
    }

    public override void Draw()
    {
        commonState.Draw();
    }
}
