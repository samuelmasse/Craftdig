namespace Craftdig;

[Server]
public class ServerTickCheck
{
    private readonly AutoResetEvent signal = new(false);

    public void Signal() => signal.Set();
    public void Wait() => signal.WaitOne();
    public void Dispose() => signal.Dispose();
}
