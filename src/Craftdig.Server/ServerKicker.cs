namespace Craftdig;

[Server]
public class ServerKicker(Log log, ServerAuth auth)
{
    private static readonly TimeSpan AuthTimeout = TimeSpan.FromSeconds(30);

    private readonly List<(NetSocket Socket, ServerIdentitySessionSnapshot Identity)> expiryCandidates = [];

    public void Tick(ReadOnlySpan<NetSocket> connected)
    {
        var now = DateTimeOffset.UtcNow;
        long nowTimestamp = Stopwatch.GetTimestamp();
        int count = 0;
        int unauthenticatedKicked = 0;
        int expiredKicked = 0;
        expiryCandidates.Clear();

        foreach (var ns in connected)
        {
            var state = ns.ServerState;

            if (state.IsAuthenticated)
            {
                if (state.IdentitySession is { } identity && identity.Ticket.ExpiresAt <= now)
                    expiryCandidates.Add((ns, identity));

                continue;
            }

            count++;

            if (Stopwatch.GetElapsedTime(state.ConnectedTimestamp, nowTimestamp) < AuthTimeout)
                continue;

            log.Warn("Kicking socket {0}", ns.Tag);
            ns.Disconnect();
            unauthenticatedKicked++;
        }

        foreach (var candidate in expiryCandidates)
        {
            if (auth.ExpireIdentitySession(candidate.Socket, candidate.Identity, now))
                expiredKicked++;
        }

        if (count > 0)
            log.Debug("There are {0} unauthenticated sockets", count - unauthenticatedKicked);

        if (expiredKicked > 0)
            log.Info("Kicked {0} sockets with expired Identity tickets", expiredKicked);
    }
}
