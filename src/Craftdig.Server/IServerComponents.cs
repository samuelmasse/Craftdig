namespace Craftdig;

[Components]
public interface IServerComponents
{
    // Socket
    DateTime ConnectedTime { get; set; }
    long ConnectionGeneration { get; set; }
    ConcurrentQueue<ServerPlayerCommand> PlayerCommands { get; set; }
    ServerPingProbe PingProbe { get; set; }
    ServerAuthChallenge? AuthChallenge { get; set; }
    ServerIdentitySessionSnapshot? IdentitySession { get; set; }
    ServerPresenceConnection? PresenceConnection { get; set; }
    string? AuthenticatedUid { get; set; }
    string? AuthenticatedUsername { get; set; }
    bool IsAuthenticated { get; set; }
}
