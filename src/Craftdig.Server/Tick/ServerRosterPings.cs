namespace Craftdig;

[Server]
public class ServerRosterPings(WorldPlayerSockets players, ServerConfig config)
{
    private readonly RosterPing[] samples = new RosterPing[config.MaxPlayers];
    private long nextProbe;

    public void Tick()
    {
        long now = Stopwatch.GetTimestamp();

        if (now < nextProbe)
            return;

        nextProbe = now + Stopwatch.Frequency;
        int count = 0;

        foreach (var socket in players.Span)
        {
            if (count < samples.Length &&
                socket.Connected &&
                socket.ServerState.PingProbe.Read(now) is { } milliseconds)
                samples[count++] = new(socket.WorldState.WorldPlayer.Id, milliseconds);
        }

        foreach (var socket in players.Span)
        {
            if (socket.Connected)
                socket.ServerState.PingProbe.Send(socket, samples.AsSpan(0, count));
        }
    }
}
