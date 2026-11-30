namespace Craftdig;

[Player]
public class PlayerMultiplayerClock(
    RootKeyboard keyboard,
    WorldTick tick,
    PlayerEnt ent,
    PlayerSlowTickReceiver slowTickReceiver)
{
    private int delay;

    public int ConsumeTicks(double time)
    {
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

        return ticks;
    }
}
