namespace Craftdig;

[Player]
public class PlayerPositionUpdateReceiver
{
    private readonly Lock gate = new();
    private PositionUpdateCommand latest;
    private int count;

    public PositionUpdateCommand Latest
    {
        get { lock (gate) return latest; }
    }

    public int Count => Volatile.Read(ref count);

    public void Receive(PositionUpdateCommand cmd)
    {
        lock (gate)
        {
            latest = cmd;
            Volatile.Write(ref count, count + 1);
        }
    }
}
