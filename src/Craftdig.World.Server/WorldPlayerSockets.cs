namespace Craftdig;

[World]
public class WorldPlayerSockets
{
    private readonly List<NetSocket> sockets = [];

    public ReadOnlySpan<NetSocket> Span => CollectionsMarshal.AsSpan(sockets);

    public void Add(NetSocket joining)
    {
        foreach (var member in sockets)
        {
            if (!member.Connected)
                continue;

            SendJoined(joining, member);
            SendJoined(member, joining);
        }

        sockets.Add(joining);
        SendJoined(joining, joining);
    }

    public void Remove(NetSocket leaving)
    {
        if (!sockets.Remove(leaving))
            return;

        var left = new PlayerLeftCommand(leaving.WorldState.WorldPlayer.Id);

        foreach (var member in sockets)
        {
            if (member.Connected)
                member.Send(left);
        }
    }

    private static void SendJoined(NetSocket recipient, NetSocket member)
    {
        var state = member.WorldState;
        recipient.Send<PlayerJoinedCommand, byte>(new(state.WorldPlayer.Id), state.DevelopmentName.AsSpan());
    }
}
