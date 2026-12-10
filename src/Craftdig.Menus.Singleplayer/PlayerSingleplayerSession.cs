namespace Craftdig;

[Player]
public class PlayerSingleplayerSession(
    WorldTick tick,
    WorldSingleplayerSimulation simulation,
    DimensionScope scope,
    DimensionInventoryBackend inventory,
    PlayerMetrics playerMetrics,
    PlayerEnt ent,
    PlayerFrontend player,
    PlayerScreenshot screenshot)
{
    public void Unload(bool traveling)
    {
        if (traveling)
            return;

        inventory.Close(ent);
        screenshot.Run();
    }

    public void StepTicks(double time, bool playing)
    {
        for (int ticks = tick.Update(time); ticks > 0; ticks--)
            StepImmediate(playing);
    }

    public void StepImmediate(bool playing)
    {
        if (playing)
            player.Tick();
        else player.NoTick();

        playerMetrics.TickMetric.Start();
        simulation.Tick();
        playerMetrics.TickMetric.End();
    }

    public void RenderFrame() => simulation.Frame(scope);
}
