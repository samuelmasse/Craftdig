namespace Craftdig;

[TestClass]
public class PlayerIdentityStatusPolicyTest
{
    [TestMethod]
    public void Evaluate_EnforcesRawInvalidFreshnessAndPendingStates()
    {
        var utcNow = DateTimeOffset.FromUnixTimeSeconds(2_000_000_000);
        DateTimeOffset future = utcNow.AddMinutes(1);

        Assert.AreEqual(PlayerIdentityStatus.Unverified, Evaluate(false, true, 10, 100, utcNow, future, true, true, future));
        Assert.AreEqual(PlayerIdentityStatus.Invalid, Evaluate(true, true, 10, 100, utcNow, future, true, true, future));
        Assert.AreEqual(PlayerIdentityStatus.Verified, Evaluate(true, false, 10, 10, utcNow, future, true, false, future));
        Assert.AreEqual(PlayerIdentityStatus.Stale, Evaluate(true, false, 11, 10, utcNow, future, true, false, future));
        Assert.AreEqual(PlayerIdentityStatus.Stale, Evaluate(true, false, 10, 100, utcNow, utcNow, true, false, future));
        Assert.AreEqual(PlayerIdentityStatus.Stale, Evaluate(true, false, 10, 100, utcNow, future, false, false, future));
        Assert.AreEqual(PlayerIdentityStatus.Stale, Evaluate(true, false, 10, null, utcNow, null, false, true, future));
        Assert.AreEqual(PlayerIdentityStatus.Pending, Evaluate(true, false, 10, null, utcNow, null, false, false, future));
        Assert.AreEqual(PlayerIdentityStatus.Pending, Evaluate(true, false, 10, null, utcNow, null, false, false, null));
        Assert.AreEqual(PlayerIdentityStatus.Unverified, Evaluate(
            true, false, 10, null, utcNow, null, false, false, null, identityExpected: false));
        Assert.AreEqual(PlayerIdentityStatus.Unverified, Evaluate(
            true, false, 10, null, utcNow, null, false, false, null, playerKnown: false));
    }

    [TestMethod]
    public void RosterRetention_KeepsEntsOnlinePlayersAndRecentEvidenceButExpiresOffChunkAtBoundary()
    {
        Assert.IsTrue(ServerContext.TryParseCanonical("play.example.com", 36676, out var context));
        using var session = WorldIdentitySession.CreateAuthenticated(context);
        var cache = new WorldIdentityCache();
        var ledger = new WorldIdentityLedger();
        var rounds = new WorldPresenceRounds(cache, ledger);
        var roster = new WorldPresenceRoster(session, cache, ledger, rounds);
        long retention = Stopwatch.Frequency * 30L;
        var issuedAt = DateTimeOffset.UtcNow;

        Guid presentEnt = Guid.NewGuid();
        cache.ObservePlayerEnt(presentEnt);

        Guid recentPlayer = Guid.NewGuid();
        var recentTicket = IdentityTicketTestData.Ticket(session, context, 1, issuedAt, recentPlayer);
        ledger.Add(recentTicket, recentTicket.RawTicket);
        roster.Touch(recentPlayer, 100);

        Guid otherDimensionPlayer = Guid.NewGuid();
        var otherTicket = IdentityTicketTestData.Ticket(session, context, 2, issuedAt, otherDimensionPlayer);
        cache.PlayerJoined(new PlayerJoinedCommand { PlayerId = otherDimensionPlayer }, []);
        ledger.Add(otherTicket, otherTicket.RawTicket);
        roster.Touch(otherDimensionPlayer, 100);

        roster.PublishNow(100 + retention);
        Assert.IsTrue(cache.Players.ContainsKey(presentEnt));
        Assert.IsTrue(cache.Players.ContainsKey(recentPlayer));
        Assert.IsTrue(cache.Players.ContainsKey(otherDimensionPlayer));

        roster.PublishNow(101 + retention);
        Assert.IsTrue(cache.Players.ContainsKey(presentEnt));
        Assert.IsFalse(cache.Players.ContainsKey(recentPlayer));
        Assert.IsTrue(cache.Players.ContainsKey(otherDimensionPlayer));
    }

    private static PlayerIdentityStatus Evaluate(
        bool transport,
        bool invalid,
        long now,
        long? deadline,
        DateTimeOffset utcNow,
        DateTimeOffset? verifiedExpiry,
        bool usable,
        bool proofSeen,
        DateTimeOffset? currentExpiry,
        bool identityExpected = true,
        bool playerKnown = true) =>
        new PlayerIdentityEvidence
        {
            HasVerifiableTransport = transport,
            IdentityExpected = identityExpected,
            PlayerKnown = playerKnown,
            Invalid = invalid,
            ProofSeen = proofSeen,
            VerifiedRoundUsable = usable,
            MonotonicNow = now,
            UtcNow = utcNow,
            VerifiedDeadline = deadline,
            VerifiedTicketExpiresAt = verifiedExpiry,
            CurrentTicketExpiresAt = currentExpiry,
        }.Evaluate();
}
