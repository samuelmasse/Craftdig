namespace Craftdig;

[Server]
public class ServerPresenceLoop(
    Log log,
    ServerConfig config,
    ServerIdentitySessionEvents inbox,
    ServerPresenceMetrics metrics)
{
    private static readonly long RoundInterval = MonotonicTime.DurationTicks(TimeSpan.FromSeconds(10));
    private static readonly long ChallengeLifetime = MonotonicTime.DurationTicks(TimeSpan.FromSeconds(15));
    private static readonly long ProofBatchDelay = MonotonicTime.DurationTicks(TimeSpan.FromMilliseconds(100));
    private static readonly long MetricsInterval = MonotonicTime.DurationTicks(TimeSpan.FromMinutes(1));

    private readonly LoopComponents components = CreateComponents(log, config, inbox, metrics);
    private LoopState state;

    public void Start()
    {
        if (state.Thread != null)
            return;

        Volatile.Write(ref state.Stop, false);
        state.Thread = new Thread(Run)
        {
            IsBackground = true,
            Name = "Craftdig presence",
        };
        state.Thread.Start();
    }

    public void Stop()
    {
        Volatile.Write(ref state.Stop, true);
        inbox.Signal();
    }

    public void Join()
    {
        state.Thread?.Join();
        state.Thread = null;
        inbox.Dispose();
        log.Info("Presence loop stopped");
    }

    private void Run()
    {
        long now = Stopwatch.GetTimestamp();
        long nextRoundTimestamp = now + RoundInterval;
        long nextMetricsTimestamp = now + MetricsInterval;
        components.Intake.Initialize(now);
        components.Fanout.Initialize(now);
        log.Info("Presence loop started with a {0:N0} byte/s egress budget", components.Fanout.EgressRate);

        try
        {
            while (!Volatile.Read(ref state.Stop))
            {
                now = Stopwatch.GetTimestamp();
                components.Sessions.RemoveDisconnected(inbox);
                components.Sessions.DrainRegistrations(inbox);
                components.Sessions.ApplyActivated();
                components.Intake.DrainChallenges();
                components.Intake.DrainProofs(now, state.CurrentRound, state.PreviousRound);

                if (now >= nextRoundTimestamp)
                {
                    FreezeRound(now);
                    nextRoundTimestamp = now + RoundInterval;
                }

                state.CurrentRound?.FlushProofsIfDue(now, ProofBatchDelay);
                state.PreviousRound?.FlushProofsIfDue(now, ProofBatchDelay);
                components.Fanout.Refill(now);
                components.Fanout.Schedule(now, state.CurrentRound, state.PreviousRound);
                PublishMetrics(now, ref nextMetricsTimestamp);
                inbox.Wait(TimeSpan.FromMilliseconds(2));
            }
        }
        finally
        {
            components.Sessions.Shutdown(inbox);
        }
    }

    private void FreezeRound(long now)
    {
        state.CurrentRound?.FlushProofs();
        state.PreviousRound = state.CurrentRound;
        RotateSessionsToDraining();

        var records = CollectChallengeRecords(now);
        metrics.RecordRound(records.Count);

        if (records.Count == 0)
        {
            state.CurrentRound = null;
            return;
        }

        state.CurrentRound = new(++state.NextRoundId, now, [.. records]);

        foreach (var session in components.Sessions.All)
        {
            session.OutputRoundId = state.CurrentRound.Id;
            session.NextRoundChunk = 0;
            session.NextProofBatch = 0;
        }
    }

    private void RotateSessionsToDraining()
    {
        foreach (var session in components.Sessions.All)
        {
            if (state.PreviousRound != null && session.OutputRoundId == state.PreviousRound.Id)
            {
                session.DrainingRoundId = state.PreviousRound.Id;
                session.NextDrainingProofBatch = session.NextProofBatch;
            }
            else
            {
                session.DrainingRoundId = 0;
                session.NextDrainingProofBatch = 0;
            }

            session.OutputRoundId = 0;
            session.RejectedProofInputs = 0;
        }
    }

    private List<PresenceChallengeRecord> CollectChallengeRecords(long now)
    {
        var records = new List<PresenceChallengeRecord>(components.Sessions.All.Count);

        foreach (var session in components.Sessions.All)
        {
            if (session.Connection.IsCanceled ||
                session.LatestChallenge is not { } challenge ||
                now - session.LatestChallengeTimestamp > ChallengeLifetime)
                continue;

            records.Add(new(session.Connection.SessionId, challenge.Sequence, challenge.Nonce));
        }

        records.Sort();
        return records;
    }

    private void PublishMetrics(long now, ref long nextMetricsTimestamp)
    {
        metrics.SetQueueDepths(inbox.Depths());
        metrics.SetCurrentRoundAge(state.CurrentRound == null
            ? 0
            : (long)((now - state.CurrentRound.StartedTimestamp) * 1000d / Stopwatch.Frequency));

        if (now < nextMetricsTimestamp)
            return;

        nextMetricsTimestamp = now + MetricsInterval;
        var value = metrics.Snapshot();
        log.Info(
            "Presence metrics: active={0}, inbox={1}, rounds={2}, challenges={3}, proofs={4}, egress={5}",
            value.ActiveSessions,
            $"{value.LifecycleQueueDepth}/{value.ChallengeQueueDepth}/{value.ProofQueueDepth}",
            $"{value.Rounds} (age={value.CurrentRoundAgeMilliseconds}ms, last={value.LastRoundChallenges})",
            $"{value.ChallengesAccepted}/{value.ChallengesRejected}",
            $"{value.ProofsAccepted}/{value.ProofsRejected}",
            $"bytes={value.BytesQueued}, bp={value.BackpressureEvents}, slow={value.SlowSocketDisconnects}");
    }

    private static LoopComponents CreateComponents(
        Log log,
        ServerConfig config,
        ServerIdentitySessionEvents inbox,
        ServerPresenceMetrics metrics)
    {
        double egressRate = Math.Max(
            PresenceRoundChunkCommandCodec.MaxSize + ProtocolLimits.FrameHeaderSize,
            config.PresenceEgressBytesPerSecond);
        var sessions = new ServerPresenceSessions(log, metrics, config.MaxPlayers, config.MaxPlayers + 16);
        var intake = new ServerPresenceIntake(inbox, metrics, sessions);
        var fanout = new ServerPresenceFanout(metrics, sessions, egressRate);
        return new(sessions, intake, fanout);
    }

    private readonly record struct LoopComponents(
        ServerPresenceSessions Sessions,
        ServerPresenceIntake Intake,
        ServerPresenceFanout Fanout);

    private struct LoopState
    {
        public Thread? Thread;
        public bool Stop;
        public long NextRoundId;
        public ServerPresenceRound? CurrentRound;
        public ServerPresenceRound? PreviousRound;
    }
}
