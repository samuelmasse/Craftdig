namespace Craftdig;

[World]
public class WorldPresenceRoster(
    WorldIdentitySession identitySession,
    WorldIdentityCache identityCache,
    WorldIdentityLedger ledger,
    WorldPresenceRounds rounds)
{
    private static readonly long RetentionTicks = MonotonicTime.DurationTicks(TimeSpan.FromSeconds(30));
    private static readonly long PublishIntervalTicks = MonotonicTime.DurationTicks(TimeSpan.FromSeconds(1));

    private RosterState state = new()
    {
        InvalidPlayers = [],
        ProofSeenPlayers = [],
        VerifiedPlayers = [],
        LastIdentityActivity = [],
        ScratchIds = [],
        CandidateIds = [],
        NextSnapshots = [],
    };

    public void MarkInvalid(Guid playerId) => state.InvalidPlayers.Add(playerId);

    public bool IsInvalid(Guid playerId) => state.InvalidPlayers.Contains(playerId);

    public void MarkProofSeen(Guid playerId) => state.ProofSeenPlayers.Add(playerId);

    public void Touch(Guid playerId, long monotonicNow) => state.LastIdentityActivity[playerId] = monotonicNow;

    public void SetVerified(ValidatedIdentityTicket ticket, Hash256 roundHash, long deadline) =>
        state.VerifiedPlayers[ticket.PlayerId] = (ticket, roundHash, deadline);

    public void PublishIfDue(long monotonicNow, Action<P256PublicKey> onKeyRemoved)
    {
        if (monotonicNow < state.NextPublishAt)
            return;

        state.NextPublishAt = monotonicNow + PublishIntervalTicks;
        PruneInactiveCore(monotonicNow, onKeyRemoved);
        PublishSnapshots(monotonicNow);
    }

    public void PublishNow(long monotonicNow)
    {
        PruneInactiveCore(monotonicNow, null);
        PublishSnapshots(monotonicNow);
    }

    public void PruneInactive(long monotonicNow) => PruneInactiveCore(monotonicNow, null);

    public void PruneInactive(long monotonicNow, Action<P256PublicKey> onKeyRemoved) =>
        PruneInactiveCore(monotonicNow, onKeyRemoved);

    public void Clear()
    {
        state.InvalidPlayers.Clear();
        state.ProofSeenPlayers.Clear();
        state.VerifiedPlayers.Clear();
        state.LastIdentityActivity.Clear();
        state.ScratchIds.Clear();
        state.CandidateIds.Clear();
        state.NextSnapshots.Clear();
        state.NextPublishAt = 0;

        if (identityCache.Players.Count > 0)
            identityCache.Publish(state.NextSnapshots);
    }

    private void PruneInactiveCore(long monotonicNow, Action<P256PublicKey>? onKeyRemoved)
    {
        var online = identityCache.OnlinePlayers;
        state.ScratchIds.Clear();

        foreach (var (playerId, lastActivity) in state.LastIdentityActivity)
        {
            if (online.ContainsKey(playerId) ||
                identityCache.IsEntPresent(playerId) ||
                monotonicNow - lastActivity <= RetentionTicks)
                continue;

            state.ScratchIds.Add(playerId);
        }

        foreach (Guid playerId in state.ScratchIds)
        {
            var removedHashes = ledger.Forget(playerId, out var removedKey);
            rounds.DropTicketProofs(removedHashes);
            rounds.ForgetPlayer(playerId);
            state.InvalidPlayers.Remove(playerId);
            state.ProofSeenPlayers.Remove(playerId);
            state.VerifiedPlayers.Remove(playerId);
            state.LastIdentityActivity.Remove(playerId);

            if (removedKey is { } key)
                onKeyRemoved?.Invoke(key);
        }
    }

    private void PublishSnapshots(long monotonicNow)
    {
        var utcNow = DateTimeOffset.UtcNow;
        var online = identityCache.OnlinePlayers;
        state.NextSnapshots.Clear();
        state.CandidateIds.Clear();

        foreach (Guid playerId in online.Keys)
            state.CandidateIds.Add(playerId);

        state.CandidateIds.UnionWith(ledger.PlayersWithTickets);
        identityCache.CopyEnts(state.ScratchIds);

        foreach (Guid playerId in state.ScratchIds)
            state.CandidateIds.Add(playerId);

        state.CandidateIds.UnionWith(state.InvalidPlayers);
        state.CandidateIds.UnionWith(state.VerifiedPlayers.Keys);

        foreach (Guid playerId in state.CandidateIds)
        {
            bool isOnline = online.TryGetValue(playerId, out var developmentName);

            if (Describe(playerId, isOnline, developmentName, monotonicNow, utcNow) is { } snapshot)
                state.NextSnapshots[playerId] = snapshot;
        }

        if (HasSnapshotChanges(identityCache.Players))
            identityCache.Publish(state.NextSnapshots);
    }

    private bool HasSnapshotChanges(IReadOnlyDictionary<Guid, PlayerIdentitySnapshot> current)
    {
        if (current.Count != state.NextSnapshots.Count)
            return true;

        foreach (var (playerId, snapshot) in state.NextSnapshots)
        {
            if (!current.TryGetValue(playerId, out var existing) || existing != snapshot)
                return true;
        }

        return false;
    }

    private PlayerIdentitySnapshot? Describe(
        Guid playerId,
        bool isOnline,
        string? developmentName,
        long monotonicNow,
        DateTimeOffset utcNow)
    {
        bool entPresent = identityCache.IsEntPresent(playerId);
        bool recentActivity = state.LastIdentityActivity.TryGetValue(playerId, out long activity) &&
            monotonicNow - activity <= RetentionTicks;

        if (!isOnline && !entPresent && !recentActivity)
            return null;

        var currentTicket = ledger.CurrentTicket(playerId);
        state.VerifiedPlayers.TryGetValue(playerId, out var verified);
        var verifiedTicket = verified.Ticket;
        var verifiedRound = verifiedTicket != null ? rounds.Find(verified.RoundHash) : null;
        var evidence = new PlayerIdentityEvidence
        {
            HasVerifiableTransport = identitySession.ServerContext != null,
            IdentityExpected = identitySession.IdentityEnabled && developmentName == null,
            PlayerKnown = entPresent || isOnline,
            Invalid = state.InvalidPlayers.Contains(playerId) || verifiedRound?.Invalid == true,
            ProofSeen = state.ProofSeenPlayers.Contains(playerId),
            VerifiedRoundUsable = verifiedRound?.Usable == true,
            MonotonicNow = monotonicNow,
            UtcNow = utcNow,
            VerifiedDeadline = verifiedTicket != null ? verified.Deadline : null,
            VerifiedTicketExpiresAt = verifiedTicket?.ExpiresAt,
            CurrentTicketExpiresAt = currentTicket?.ExpiresAt,
        };
        var status = evidence.Evaluate();
        var displayTicket = status == PlayerIdentityStatus.Verified ? verifiedTicket : currentTicket;
        return new(
            playerId,
            displayTicket?.Username,
            status,
            entPresent,
            status == PlayerIdentityStatus.Unverified ? developmentName : null,
            isOnline);
    }

    private struct RosterState
    {
        public HashSet<Guid> InvalidPlayers;
        public HashSet<Guid> ProofSeenPlayers;
        public Dictionary<Guid, (ValidatedIdentityTicket Ticket, Hash256 RoundHash, long Deadline)> VerifiedPlayers;
        public Dictionary<Guid, long> LastIdentityActivity;
        public List<Guid> ScratchIds;
        public HashSet<Guid> CandidateIds;
        public Dictionary<Guid, PlayerIdentitySnapshot> NextSnapshots;
        public long NextPublishAt;
    }
}
