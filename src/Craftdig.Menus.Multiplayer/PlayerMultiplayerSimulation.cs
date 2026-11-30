namespace Craftdig;

[Player]
public class PlayerMultiplayerSimulation(
    WorldClock clock,
    DimensionContext context,
    PlayerMetrics playerMetrics,
    PlayerFrontend player,
    PlayerClient client,
    PlayerMultiplayerClock multiplayerClock)
{
    public void StepFrame(double time, bool playing)
    {
        client.Sync();

        for (int ticks = multiplayerClock.ConsumeTicks(time); ticks > 0; ticks--)
        {
            clock.Tick();

            if (playing)
                player.Tick();
            else player.NoTick();

            playerMetrics.TickMetric.Start();
            client.Stream();
            context.Tick();
            client.Tick();
            playerMetrics.TickMetric.End();
        }

        player.Update(time);
    }

    public void RenderFrame() => client.Frame();
}
