namespace Craftdig;

[World]
public class WorldPingReceiver(WorldIdentityCache identityCache)
{
    private readonly Lock gate = new();
    private readonly Dictionary<Guid, ushort> samples = [];
    private long received;
    private double latency;

    public double Latency => Volatile.Read(ref latency);

    public ushort? Milliseconds(Guid playerId)
    {
        lock (gate)
        {
            if (Stopwatch.GetElapsedTime(received) < RosterPing.MaxAge && samples.TryGetValue(playerId, out var value))
                return value;

            return null;
        }
    }

    public void Receive(NetSocket source, ReadOnlySpan<byte> body)
    {
        int headerSize = Unsafe.SizeOf<PingCommand>();
        int recordSize = Unsafe.SizeOf<RosterPing>();
        int bytes = body.Length - headerSize;

        if (bytes < 0 || bytes % recordSize != 0 || bytes / recordSize > ProtocolLimits.MaxPresencePlayers)
        {
            source.Disconnect();
            return;
        }

        var ping = MemoryMarshal.Read<PingCommand>(body);

        if (double.IsFinite(ping.Latency) && ping.Latency >= 0)
            Volatile.Write(ref latency, ping.Latency);

        source.Send(new PongCommand { Ping = ping, RosterOpen = identityCache.IsPlayerListOpen });
        var records = MemoryMarshal.Cast<byte, RosterPing>(body[headerSize..]);

        lock (gate)
        {
            samples.Clear();

            foreach (var record in records)
                samples[record.PlayerId] = record.Milliseconds;

            received = Stopwatch.GetTimestamp();
        }
    }
}
