namespace Craftdig;

[Player]
public class PlayerMultiplayerClock(
    AppControls controls,
    WorldTick tick,
    PlayerEnt ent,
    PlayerSlowTickReceiver slowTickReceiver)
{
    private int delay;

    public int ConsumeTicks(double time)
    {
        int ticks = Math.Min(tick.Update(time), 8);

        if (ent.IsCreativePlayer && controls.MultiplayerStepTick.WasPressed)
            ticks++;
        if (ent.IsCreativePlayer && controls.MultiplayerDelayTick.WasPressed)
            delay++;

        while (delay > 0 && ticks > 0)
        {
            ticks--;
            delay--;
        }

        while (ticks > 0 && slowTickReceiver.ShouldSlowTick())
            ticks--;

        return ticks;
    }
}
