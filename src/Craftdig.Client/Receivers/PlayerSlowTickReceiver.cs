namespace Craftdig;

[Player]
public class PlayerSlowTickReceiver
{
    private int count;
    private int register;

    public int Count => Volatile.Read(ref count);

    public void Receive() => Interlocked.Increment(ref count);

    public bool ShouldSlowTick()
    {
        int current = Volatile.Read(ref count);
        bool val = current > register;
        register = current;
        return val;
    }
}
