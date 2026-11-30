namespace Craftdig;

[TestClass]
public class PlayerPresenceIdentityRetentionTest
{
    [TestMethod]
    public void ExpiredOffChunkIdentitiesReleaseTheBoundedPlayerCapacity()
    {
        Assert.IsTrue(ServerContext.TryParseCanonical("play.example.com", 36676, out var context));
        using var session = WorldIdentitySession.CreateAuthenticated(context);
        var cache = new WorldIdentityCache();
        var ledger = new WorldIdentityLedger();
        var rounds = new WorldPresenceRounds(cache, ledger);
        var roster = new WorldPresenceRoster(session, cache, ledger, rounds);
        DateTimeOffset issuedAt = DateTimeOffset.UtcNow;
        const long activityTimestamp = 100;

        for (int i = 1; i <= ProtocolLimits.MaxPresencePlayers; i++)
        {
            var ticket = IdentityTicketTestData.Ticket(session, context, i, issuedAt);
            Assert.IsTrue(ledger.Add(ticket, ticket.RawTicket).Stored);
            roster.Touch(ticket.PlayerId, activityTimestamp);
        }

        Assert.AreEqual(ProtocolLimits.MaxPresencePlayers, ledger.StoredPlayerCount);
        var overflow = IdentityTicketTestData.Ticket(session, context, ProtocolLimits.MaxPresencePlayers + 1, issuedAt);
        Assert.IsFalse(ledger.Add(overflow, overflow.RawTicket).Stored);
        Assert.AreEqual(ProtocolLimits.MaxPresencePlayers, ledger.StoredPlayerCount);

        roster.PruneInactive(activityTimestamp + 31 * Stopwatch.Frequency);
        Assert.AreEqual(0, ledger.StoredPlayerCount);

        var replacement = IdentityTicketTestData.Ticket(session, context, ProtocolLimits.MaxPresencePlayers + 2, issuedAt);
        Assert.IsTrue(ledger.Add(replacement, replacement.RawTicket).Stored);
        Assert.AreEqual(1, ledger.StoredPlayerCount);
    }
}
