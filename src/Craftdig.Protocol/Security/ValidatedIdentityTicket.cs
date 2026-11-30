namespace Craftdig;

public class ValidatedIdentityTicket
{
    private readonly byte[] rawTicket;
    private readonly TicketData data;

    public Hash256 TicketHash => data.TicketHash;
    public Guid PlayerId => data.PlayerId;
    public string Username => data.Username;
    public SessionId SessionId => data.SessionId;
    public ServerContext ServerContext => data.ServerContext;
    public P256PublicKey PublicKey => data.PublicKey;
    public string KeyId => data.KeyId;
    public Guid TicketId => data.TicketId;
    public DateTimeOffset IssuedAt => data.IssuedAt;
    public DateTimeOffset NotBefore => data.NotBefore;
    public DateTimeOffset ExpiresAt => data.ExpiresAt;
    public ReadOnlySpan<byte> RawTicket => rawTicket;
    public int RawTicketSize => rawTicket.Length;

    public ValidatedIdentityTicket(
        ReadOnlySpan<byte> rawTicket,
        Guid playerId,
        string username,
        SessionId sessionId,
        ServerContext serverContext,
        P256PublicKey publicKey,
        string keyId,
        Guid ticketId,
        DateTimeOffset issuedAt,
        DateTimeOffset notBefore,
        DateTimeOffset expiresAt)
    {
        if (!PlayerIdentityCommandCodec.IsCompactJwt(rawTicket))
            throw new ArgumentException("The raw ticket is not a bounded compact JWT.", nameof(rawTicket));
        if (playerId == Guid.Empty)
            throw new ArgumentException("The player ID cannot be empty.", nameof(playerId));
        if (ticketId == Guid.Empty)
            throw new ArgumentException("The ticket ID cannot be empty.", nameof(ticketId));
        if (string.IsNullOrEmpty(username))
            throw new ArgumentException("The username cannot be empty.", nameof(username));
        if (string.IsNullOrEmpty(keyId))
            throw new ArgumentException("The signing key ID cannot be empty.", nameof(keyId));
        if (notBefore < issuedAt || expiresAt <= notBefore || expiresAt - issuedAt > TimeSpan.FromMinutes(15))
            throw new ArgumentException("The ticket timestamps do not describe a valid 15-minute lifetime.", nameof(expiresAt));

        this.rawTicket = rawTicket.ToArray();
        data = new(
            Hash256.Compute(this.rawTicket),
            playerId,
            username,
            sessionId,
            serverContext,
            publicKey,
            keyId,
            ticketId,
            issuedAt,
            notBefore,
            expiresAt);
    }

    public bool TryCopyRawTicket(Span<byte> destination)
    {
        if (destination.Length < rawTicket.Length)
            return false;

        rawTicket.CopyTo(destination);
        return true;
    }

    private readonly record struct TicketData(
        Hash256 TicketHash,
        Guid PlayerId,
        string Username,
        SessionId SessionId,
        ServerContext ServerContext,
        P256PublicKey PublicKey,
        string KeyId,
        Guid TicketId,
        DateTimeOffset IssuedAt,
        DateTimeOffset NotBefore,
        DateTimeOffset ExpiresAt);
}
