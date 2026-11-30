namespace Craftdig;

[Server]
public class ServerTickTimer(ServerTickCheck tickCheck)
{
    private Timer? timer;

    public void Start()
    {
        timer = new Timer(_ => tickCheck.Signal(), null, TimeSpan.Zero, TimeSpan.FromMilliseconds(4));
    }

    public void Stop()
    {
        if (timer == null)
            return;

        using var stopped = new ManualResetEvent(false);
        timer.Dispose(stopped);
        stopped.WaitOne();
        timer = null;
        tickCheck.Dispose();
    }
}
