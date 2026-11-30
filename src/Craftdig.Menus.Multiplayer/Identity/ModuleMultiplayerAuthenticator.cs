namespace Craftdig;

[Module]
public class ModuleMultiplayerAuthenticator(
    Log log,
    AppClientOptions clientOptions,
    ModuleIdentityTicketClient identityTickets)
{
    private static readonly TimeSpan ExchangeTimeout = TimeSpan.FromSeconds(20);

    private ExchangeState exchange;

    public void Authenticate(NetSocket socket, WorldIdentitySession identitySession, CancellationToken cancellationToken)
    {
        var loop = new NetLoop(log);
        exchange.PushCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        exchange.ResultEvent = ListenForResult(loop);
        var nonceListener = new NonceListener(log);
        loop.RegisterDecoded<ReadyAuthCommand, Nonce256>(ReadyAuthCommandCodec.TryRead, nonceListener.Receive);
        (exchange.LoopThread, exchange.PushThread) = StartExchangeThreads(loop, socket, exchange.ResultEvent, exchange.PushCancellation);

        var stopwatch = Stopwatch.StartNew();
        var pendingTicket = SendCredentials(socket, identitySession, nonceListener, exchange.LoopThread, stopwatch, cancellationToken);

        while (exchange.LoopThread.IsAlive && !exchange.ResultEvent.IsSet && stopwatch.Elapsed < ExchangeTimeout)
            Wait(cancellationToken);

        if (!exchange.ResultEvent.IsSet)
        {
            throw stopwatch.Elapsed >= ExchangeTimeout
                ? new TimeoutException("Timed out while authenticating with the multiplayer server.")
                : new InvalidDataException("The multiplayer server rejected authentication.");
        }

        if (pendingTicket != null)
            identitySession.InstallTicket(pendingTicket);

        log.Info("Multiplayer server accepted authentication");
        Stop();
    }

    public void Stop()
    {
        exchange.PushCancellation?.Cancel();
        exchange.LoopThread?.Join();
        exchange.PushThread?.Join();
        exchange.ResultEvent?.Dispose();
        exchange.PushCancellation?.Dispose();
        exchange = default;
    }

    private static (Thread Receive, Thread Push) StartExchangeThreads(
        NetLoop loop,
        NetSocket socket,
        ManualResetEventSlim resultEvent,
        CancellationTokenSource pushCancellation)
    {
        var receive = new Thread(() =>
        {
            try
            {
                loop.RunUntil(socket, () => resultEvent.IsSet);
            }
            catch (Exception e) when (e is IOException or InvalidDataException or SocketException or ObjectDisposedException)
            {
            }
            finally
            {
                pushCancellation.Cancel();
            }
        })
        {
            IsBackground = true,
            Name = "Craftdig authentication receive",
        };
        var push = new Thread(() =>
        {
            try
            {
                socket.Push(pushCancellation.Token);
            }
            catch (Exception e) when (e is IOException or SocketException or ObjectDisposedException)
            {
            }
        })
        {
            IsBackground = true,
            Name = "Craftdig authentication send",
        };

        receive.Start();
        push.Start();
        return (receive, push);
    }

    private ValidatedIdentityTicket? SendCredentials(
        NetSocket socket,
        WorldIdentitySession identitySession,
        NonceListener nonceListener,
        Thread loopThread,
        Stopwatch stopwatch,
        CancellationToken cancellationToken)
    {
        if (!identitySession.IdentityEnabled)
        {
            socket.Send<NoAuthCommand, byte>(Encoding.UTF8.GetBytes(clientOptions.NoAuthUser!));
            return null;
        }

        var pendingTicket = identityTickets.Request(identitySession, cancellationToken);
        var nonce = AcquireNonce(socket, stopwatch, nonceListener, loopThread, cancellationToken);
        var signature = identitySession.SignAuthentication(pendingTicket, nonce);
        byte[] completeAuth = new byte[pendingTicket.RawTicketSize + P256Signature.Size];

        if (!CompleteAuthCommandCodec.TryWrite(
                completeAuth,
                pendingTicket.RawTicket,
                signature,
                out int written) || written != completeAuth.Length)
            throw new InvalidDataException("Unable to encode the multiplayer proof-of-possession response.");

        socket.SendRaw<CompleteAuthCommand>(completeAuth);
        return pendingTicket;
    }

    private Nonce256 AcquireNonce(
        NetSocket socket,
        Stopwatch stopwatch,
        NonceListener nonceListener,
        Thread loopThread,
        CancellationToken cancellationToken)
    {
        socket.SendRaw<BeginAuthCommand>([]);
        Nonce256? nonce = nonceListener.Read();

        while (loopThread.IsAlive && nonce == null && stopwatch.Elapsed < ExchangeTimeout)
        {
            Wait(cancellationToken);
            nonce = nonceListener.Read();
        }

        if (nonce == null)
        {
            log.Warn("Multiplayer server did not provide a usable authentication challenge; receive loop alive: {0}", loopThread.IsAlive);
            throw new InvalidDataException("The multiplayer server did not provide a valid authentication nonce.");
        }

        return nonce.Value;
    }

    private static ManualResetEventSlim ListenForResult(NetLoop loop)
    {
        var resultEvent = new ManualResetEventSlim(false);
        loop.RegisterGuarded<ResultAuthCommand>(static data => data.IsEmpty, (_, _) => resultEvent.Set());
        return resultEvent;
    }

    private static void Wait(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        cancellationToken.WaitHandle.WaitOne(10);
    }

    private struct ExchangeState
    {
        public CancellationTokenSource? PushCancellation;
        public ManualResetEventSlim? ResultEvent;
        public Thread? LoopThread;
        public Thread? PushThread;
    }

    private class NonceListener(Log log)
    {
        private readonly Lock gate = new();
        private Nonce256? nonce;

        public void Receive(NetSocket ns, Nonce256 parsed)
        {
            lock (gate)
            {
                if (nonce != null)
                {
                    log.Warn("Rejecting duplicate multiplayer authentication challenge");
                    ns.Disconnect();
                    return;
                }

                nonce = parsed;
            }
        }

        public Nonce256? Read()
        {
            lock (gate)
                return nonce;
        }
    }
}
