namespace Craftdig;

public class ServerPingProbe
{
    private readonly Lock gate = new();
    private long pending;
    private long received;
    private double latency;
    private ushort milliseconds;
    private bool rosterOpen;

    public ushort? Read(long now)
    {
        lock (gate)
            return received != 0 && Stopwatch.GetElapsedTime(received, now) < RosterPing.MaxAge ? milliseconds : null;
    }

    public void Send(NetSocket socket, ReadOnlySpan<RosterPing> samples)
    {
        lock (gate)
        {
            long now = Stopwatch.GetTimestamp();

            if (pending != 0 && Stopwatch.GetElapsedTime(pending, now) < RosterPing.MaxAge)
                return;

            var ping = new PingCommand { Timestamp = now, Latency = latency };
            var header = MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref ping, 1));
            var payload = rosterOpen ? MemoryMarshal.AsBytes(samples) : [];
            pending = socket.TrySend(PingCommand.CommandId, header, payload) ? now : 0;
        }
    }

    public void Receive(PongCommand pong)
    {
        lock (gate)
        {
            if (pending == 0 || pong.Ping.Timestamp != pending)
                return;

            long now = Stopwatch.GetTimestamp();
            var elapsed = Stopwatch.GetElapsedTime(pending, now);
            pending = 0;

            if (elapsed >= RosterPing.MaxAge)
                return;

            received = now;
            latency = elapsed.TotalMilliseconds;
            milliseconds = (ushort)Math.Min(elapsed.TotalMilliseconds, ushort.MaxValue);
            rosterOpen = pong.RosterOpen;
        }
    }
}
