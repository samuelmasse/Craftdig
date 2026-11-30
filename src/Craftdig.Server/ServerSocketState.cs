namespace Craftdig;

public class ServerSocketState
{
    private readonly ServerPlayerCommandQueue playerCommands = new();
    private readonly ServerPingProbe pingProbe = new();
    private long connectedTimestamp = Stopwatch.GetTimestamp();
    private long connectionGeneration;
    private AuthState auth;

    public ServerPlayerCommandQueue PlayerCommands => playerCommands;
    public ServerPingProbe PingProbe => pingProbe;

    public long ConnectedTimestamp
    {
        get => Volatile.Read(ref connectedTimestamp);
        set => Volatile.Write(ref connectedTimestamp, value);
    }

    public long ConnectionGeneration
    {
        get => Volatile.Read(ref connectionGeneration);
        set => Volatile.Write(ref connectionGeneration, value);
    }

    public ServerAuthChallenge? AuthChallenge
    {
        get => Volatile.Read(ref auth.Challenge);
        set => Volatile.Write(ref auth.Challenge, value);
    }

    public ServerIdentitySessionSnapshot? IdentitySession
    {
        get => Volatile.Read(ref auth.IdentitySession);
        set => Volatile.Write(ref auth.IdentitySession, value);
    }

    public ServerPresenceConnection? PresenceConnection
    {
        get => Volatile.Read(ref auth.PresenceConnection);
        set => Volatile.Write(ref auth.PresenceConnection, value);
    }

    public string? AuthenticatedUid
    {
        get => Volatile.Read(ref auth.AuthenticatedUid);
        set => Volatile.Write(ref auth.AuthenticatedUid, value);
    }

    public string? AuthenticatedUsername
    {
        get => Volatile.Read(ref auth.AuthenticatedUsername);
        set => Volatile.Write(ref auth.AuthenticatedUsername, value);
    }

    public bool IsAuthenticated
    {
        get => Volatile.Read(ref auth.IsAuthenticated);
        set => Volatile.Write(ref auth.IsAuthenticated, value);
    }

    private struct AuthState
    {
        public ServerAuthChallenge? Challenge;
        public ServerIdentitySessionSnapshot? IdentitySession;
        public ServerPresenceConnection? PresenceConnection;
        public string? AuthenticatedUid;
        public string? AuthenticatedUsername;
        public bool IsAuthenticated;
    }
}
