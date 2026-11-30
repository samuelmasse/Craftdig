namespace Craftdig;

[Server]
public class ServerPresenceMetrics
{
    private MetricsState state;

    public ServerPresenceMetricsSnapshot Snapshot() => new(
        Volatile.Read(ref state.ActiveSessions),
        Volatile.Read(ref state.LifecycleQueueDepth),
        Volatile.Read(ref state.ChallengeQueueDepth),
        Volatile.Read(ref state.ProofQueueDepth),
        Volatile.Read(ref state.Rounds),
        Volatile.Read(ref state.CurrentRoundAgeMilliseconds),
        Volatile.Read(ref state.LastRoundChallenges),
        Volatile.Read(ref state.ChallengesAccepted),
        Volatile.Read(ref state.ChallengesRejected),
        Volatile.Read(ref state.ProofsAccepted),
        Volatile.Read(ref state.ProofsRejected),
        Volatile.Read(ref state.BytesQueued),
        Volatile.Read(ref state.BackpressureEvents),
        Volatile.Read(ref state.SlowSocketDisconnects));

    public void SetActiveSessions(int count) => Volatile.Write(ref state.ActiveSessions, count);

    public void SetQueueDepths(ServerPresenceInboxDepths depths)
    {
        Volatile.Write(ref state.LifecycleQueueDepth, depths.Lifecycle);
        Volatile.Write(ref state.ChallengeQueueDepth, depths.Challenges);
        Volatile.Write(ref state.ProofQueueDepth, depths.Proofs);
    }

    public void SetCurrentRoundAge(long milliseconds) =>
        Volatile.Write(ref state.CurrentRoundAgeMilliseconds, milliseconds);

    public void RecordRound(int challengeCount)
    {
        Volatile.Write(ref state.Rounds, state.Rounds + 1);
        Volatile.Write(ref state.LastRoundChallenges, challengeCount);
    }

    public void RecordChallengeAccepted() => Volatile.Write(ref state.ChallengesAccepted, state.ChallengesAccepted + 1);
    public void RecordChallengeRejected() => Interlocked.Increment(ref state.ChallengesRejected);
    public void RecordProofAccepted() => Volatile.Write(ref state.ProofsAccepted, state.ProofsAccepted + 1);
    public void RecordProofRejected() => Interlocked.Increment(ref state.ProofsRejected);
    public void RecordBytesQueued(int count) => Volatile.Write(ref state.BytesQueued, state.BytesQueued + count);
    public void RecordBackpressure() => Volatile.Write(ref state.BackpressureEvents, state.BackpressureEvents + 1);
    public void RecordSlowSocketDisconnect() =>
        Volatile.Write(ref state.SlowSocketDisconnects, state.SlowSocketDisconnects + 1);

    private struct MetricsState
    {
        public long ActiveSessions;
        public long LifecycleQueueDepth;
        public long ChallengeQueueDepth;
        public long ProofQueueDepth;
        public long Rounds;
        public long CurrentRoundAgeMilliseconds;
        public long LastRoundChallenges;
        public long ChallengesAccepted;
        public long ChallengesRejected;
        public long ProofsAccepted;
        public long ProofsRejected;
        public long BytesQueued;
        public long BackpressureEvents;
        public long SlowSocketDisconnects;
    }
}
