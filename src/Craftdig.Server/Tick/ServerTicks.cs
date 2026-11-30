namespace Craftdig;

[Server]
public class ServerTicks(
    Log log,
    WorldTick tick,
    ServerTickCheck tickCheck,
    ServerTick serverTick)
{
    private Thread? thread;
    private bool stop;

    public void Start()
    {
        thread = new(Run);
        thread.Start();

        log.Trace("Ticks started");
    }

    public void Stop()
    {
        Volatile.Write(ref stop, true);
        tickCheck.Signal();
    }

    public void Join()
    {
        thread?.Join();
        log.Trace("Ticks stopped");
    }

    public void Run()
    {
        var sw = Stopwatch.StartNew();
        double prev = 0;

        while (!Volatile.Read(ref stop))
        {
            tickCheck.Wait();

            if (Volatile.Read(ref stop))
                break;

            var time = sw.Elapsed.TotalSeconds;
            var dt = time - prev;
            prev = time;

            int ticks = tick.Update(dt);

            while (ticks > 0 && !Volatile.Read(ref stop))
            {
                var start = sw.Elapsed.TotalMilliseconds;

                if (log.Level >= LogLevel.Trace)
                    log.Trace("Tick started");

                serverTick.Tick();
                ticks--;

                if (log.Level >= LogLevel.Trace)
                    log.Trace("Tick took {0} ms", Math.Round(sw.Elapsed.TotalMilliseconds - start, 4));
            }
        }
    }
}
