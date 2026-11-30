namespace Craftdig;

public class ServerPresenceSession(ServerPresenceConnection connection, int identityQueueCapacity) : IDisposable
{
    private readonly Queue<ValidatedIdentityTicket> identityQueue = [];
    private ECDsa? publicKey;
    private SessionState state = new()
    {
        InitialIdentitySnapshotPending = true,
        PreferIdentityOutput = true,
    };

    public ServerPresenceConnection Connection => connection;
    public ServerIdentitySessionSnapshot? Identity => state.Identity;
    public Hash256 ServerContextHash => state.ServerContextHash;
    public ulong LatestChallengeSequence { get => state.LatestChallengeSequence; set => state.LatestChallengeSequence = value; }
    public PresenceChallenge? LatestChallenge { get => state.LatestChallenge; set => state.LatestChallenge = value; }
    public long LatestChallengeTimestamp { get => state.LatestChallengeTimestamp; set => state.LatestChallengeTimestamp = value; }
    public long OutputRoundId { get => state.OutputRoundId; set => state.OutputRoundId = value; }
    public int NextRoundChunk { get => state.NextRoundChunk; set => state.NextRoundChunk = value; }
    public int NextProofBatch { get => state.NextProofBatch; set => state.NextProofBatch = value; }
    public long DrainingRoundId { get => state.DrainingRoundId; set => state.DrainingRoundId = value; }
    public int NextDrainingProofBatch { get => state.NextDrainingProofBatch; set => state.NextDrainingProofBatch = value; }
    public int RejectedProofInputs { get => state.RejectedProofInputs; set => state.RejectedProofInputs = value; }
    public int SlowSendStrikes { get => state.SlowSendStrikes; set => state.SlowSendStrikes = value; }
    public long NextSendAttemptTimestamp { get => state.NextSendAttemptTimestamp; set => state.NextSendAttemptTimestamp = value; }
    public bool InitialIdentitySnapshotPending
    {
        get => state.InitialIdentitySnapshotPending;
        set => state.InitialIdentitySnapshotPending = value;
    }

    public bool PreferIdentityOutput { get => state.PreferIdentityOutput; set => state.PreferIdentityOutput = value; }
    public bool IsVerified => state.Identity != null;
    public int QueuedIdentityCount => identityQueue.Count;

    public void InstallIdentity(ServerIdentitySessionSnapshot identity)
    {
        state.Identity = identity;
        state.ServerContextHash = identity.Ticket.ServerContext.ComputeHash();
        publicKey ??= identity.Ticket.PublicKey.CreateEcdsa();
    }

    public bool VerifyProof(Hash256 digest, P256Signature signature) =>
        publicKey != null && signature.VerifyHash(publicKey, digest);

    public bool HasProofFor(long roundId) =>
        state.LastProofRoundId == roundId || state.PriorProofRoundId == roundId;

    public void RecordProofFor(long roundId)
    {
        state.PriorProofRoundId = state.LastProofRoundId;
        state.LastProofRoundId = roundId;
    }

    public bool TryEnqueueIdentity(ValidatedIdentityTicket ticket)
    {
        if (identityQueue.Count >= identityQueueCapacity)
            return false;

        identityQueue.Enqueue(ticket);
        return true;
    }

    public bool TryPeekIdentity([MaybeNullWhen(false)] out ValidatedIdentityTicket ticket) =>
        identityQueue.TryPeek(out ticket);

    public void DequeueIdentity() => identityQueue.Dequeue();

    public void Dispose() => publicKey?.Dispose();

    private struct SessionState
    {
        public ServerIdentitySessionSnapshot? Identity;
        public Hash256 ServerContextHash;
        public ulong LatestChallengeSequence;
        public PresenceChallenge? LatestChallenge;
        public long LatestChallengeTimestamp;
        public long OutputRoundId;
        public int NextRoundChunk;
        public int NextProofBatch;
        public long DrainingRoundId;
        public int NextDrainingProofBatch;
        public long LastProofRoundId;
        public long PriorProofRoundId;
        public int RejectedProofInputs;
        public int SlowSendStrikes;
        public long NextSendAttemptTimestamp;
        public bool InitialIdentitySnapshotPending;
        public bool PreferIdentityOutput;
    }
}
