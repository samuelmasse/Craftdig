namespace Craftdig;

[World]
public class WorldTick
{
    private readonly double rate = 20;
    private double accumulator;
    private float speed = 1f;

    public double Rate => rate;
    public double Alpha => accumulator / Interval;
    public double Interval => 1 / rate;
    public ref float Speed => ref speed;

    public int Update(double delta)
    {
        if (speed <= 0f)
            return 0;

        accumulator += delta * speed;
        int ticks = (int)(accumulator * rate);
        accumulator -= ticks / rate;
        return ticks;
    }
}
