namespace Craftdig;

[World]
public class WorldPlayerSessionJoiner(
    WorldIndicesWrapper indicesWrapper,
    WorldPlayerSockets playerSockets)
{
    public bool HasConnectedSession(EntMutIdx worldPlayer)
    {
        foreach (var socket in playerSockets.Span)
        {
            if (socket.Connected && socket.WorldState.WorldPlayer == worldPlayer)
                return true;
        }

        return false;
    }

    public void Attach(NetSocket ns, EntMutIdx worldPlayer, byte[]? developmentName)
    {
        var worldState = ns.WorldState;
        worldState.WorldPlayer = worldPlayer;
        worldState.DevelopmentName = developmentName;
        worldPlayer.Tag = ns.Tag;

        ns.Send<WorldIndicesUpdateCommand, byte>(indicesWrapper.Wrap());
        playerSockets.Add(ns);
    }
}
