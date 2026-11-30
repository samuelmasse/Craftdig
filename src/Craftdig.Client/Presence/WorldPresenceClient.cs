namespace Craftdig;

[World]
public class WorldPresenceClient(
    Log log,
    WorldIdentitySession identitySession,
    WorldNetLoop loop,
    WorldSocket socket,
    WorldPresenceInbox inbox,
    WorldPresenceProcessor processor,
    WorldChallengeScheduler challenges)
{
    private static readonly TimeSpan WorkerPollInterval = TimeSpan.FromMilliseconds(100);

    private RuntimeState runtime;

    public void Start()
    {
        if (runtime.WorkerThread != null || runtime.ChallengeThread != null)
            throw new InvalidOperationException("The presence client is already running.");

        log.Info(
            "Starting client presence security; Identity enabled: {0}, server context available: {1}",
            identitySession.IdentityEnabled,
            identitySession.ServerContext != null);
        loop.RegisterGuarded<PlayerIdentityCommand>(
            static data => PlayerIdentityCommandCodec.TryRead(data, out _),
            (_, data) => inbox.Enqueue(WorldPresenceLane.Identity, data));
        loop.RegisterGuarded<PresenceRoundChunkCommand>(
            static data => PresenceRoundChunkCommandCodec.TryRead(data, out _, out _),
            (_, data) => inbox.Enqueue(WorldPresenceLane.Round, data));
        loop.RegisterGuarded<PresenceProofBatchCommand>(
            static data => PresenceProofBatchCommandCodec.TryRead(data, out _, out _),
            (_, data) =>
            {
                if (data.Length > PresenceProofBatchCommandCodec.HeaderSize)
                    inbox.Enqueue(WorldPresenceLane.Proof, data);
            });

        var cancellation = new CancellationTokenSource();
        var cancellationToken = cancellation.Token;
        inbox.Open();

        var workerThread = new Thread(() => RunWorker(cancellationToken))
        {
            IsBackground = true,
            Name = "Craftdig presence verifier",
        };
        var challengeThread = new Thread(() => challenges.Run(cancellationToken))
        {
            IsBackground = true,
            Name = "Craftdig presence challenges",
        };
        runtime = new()
        {
            Cancellation = cancellation,
            WorkerThread = workerThread,
            ChallengeThread = challengeThread,
        };
        workerThread.Start();
        challengeThread.Start();
    }

    public void Stop()
    {
        inbox.Close();
        runtime.Cancellation?.Cancel();
        runtime.ChallengeThread?.Join();
        runtime.WorkerThread?.Join();
        runtime.Cancellation?.Dispose();
        runtime = default;
        inbox.Dispose();

        challenges.Clear();
        processor.Clear();
        log.Info("Client presence security stopped and all identity evidence was cleared");
    }

    private void RunWorker(CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested && socket.Connected)
            {
                if (!processor.Step(challenges.Snapshot(), cancellationToken))
                    inbox.WaitForWork(WorkerPollInterval);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception e) when (e is IOException or SocketException or ObjectDisposedException)
        {
            log.Warn("Presence verifier worker failed with {0}; disconnecting", e.GetType().Name);
            socket.Disconnect();
        }
    }

    private struct RuntimeState
    {
        public CancellationTokenSource? Cancellation;
        public Thread? WorkerThread;
        public Thread? ChallengeThread;
    }
}
