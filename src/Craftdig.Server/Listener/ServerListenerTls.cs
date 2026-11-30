namespace Craftdig;

[Server]
public class ServerListenerTls(
    Log log,
    ServerDefaults defaults,
    ServerConfig config,
    ServerListenerLoop listenerLoop,
    ServerClientLoop clientLoop,
    ServerLoadCertificateAction loadCertificateAction)
{
    private const int TlsPort = 36676;
    private const int MaxPendingHandshakes = 32;
    private static readonly TimeSpan HandshakeTimeout = TimeSpan.FromSeconds(5);

    private RuntimeState state;

    public void Start()
    {
        if (config.DisableTls ?? defaults.DisableTls)
            return;

        var cert = loadCertificateAction.Run();
        state.Certificate = cert;
        (state.Thread, state.Stop) = listenerLoop.Run(TlsPort, (tcp, stopToken) => BeginHandshake(tcp, cert, stopToken));
        state.Thread.Start();

        log.Info("Listening on TLS port {0}...", TlsPort);
    }

    public void Stop() => state.Stop?.Invoke();

    public void Join()
    {
        state.Thread?.Join();
        WaitForPendingHandshakes();
        state.Certificate?.Dispose();
        state.Certificate = null;
        log.Info("Listener TLS stopped");
    }

    private void WaitForPendingHandshakes()
    {
        long start = Stopwatch.GetTimestamp();

        while (Volatile.Read(ref state.PendingHandshakes) > 0 &&
            Stopwatch.GetElapsedTime(start) < HandshakeTimeout)
            Thread.Sleep(5);
    }

    private void BeginHandshake(TcpClient tcp, X509Certificate2 cert, CancellationToken stopToken)
    {
        if (Interlocked.Increment(ref state.PendingHandshakes) > MaxPendingHandshakes)
        {
            Interlocked.Decrement(ref state.PendingHandshakes);
            log.Warn("Rejecting TLS connection {0}: too many pending handshakes", tcp.Client.RemoteEndPoint);
            tcp.Dispose();
            return;
        }

        ThreadPool.QueueUserWorkItem(_ => CompleteHandshake(tcp, cert, stopToken));
    }

    private void CompleteHandshake(TcpClient tcp, X509Certificate2 cert, CancellationToken stopToken)
    {
        var remote = tcp.Client.RemoteEndPoint;
        SslStream? ssl = null;

        try
        {
            if (stopToken.IsCancellationRequested)
            {
                tcp.Dispose();
                return;
            }

            ssl = new SslStream(tcp.GetStream(), false);
            var options = new SslServerAuthenticationOptions
            {
                ServerCertificate = cert,
                EnabledSslProtocols = SslProtocols.Tls13,
                ClientCertificateRequired = false,
                CertificateRevocationCheckMode = X509RevocationMode.Online
            };

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(stopToken);
            cts.CancelAfter(HandshakeTimeout);
            ssl.AuthenticateAsServerAsync(options, cts.Token).GetAwaiter().GetResult();

            log.Info(
                "TLS server handshake succeeded for socket {0}; protocol: {1}, cipher: {2}",
                remote,
                ssl.SslProtocol,
                ssl.NegotiatedCipherSuite);

            var socket = new NetSocket(log, tcp, ssl) { IsTransportSecure = true };
            ssl = null;
            clientLoop.Start(socket);
        }
        catch (Exception e) when (e is AuthenticationException or OperationCanceledException or
            IOException or SocketException or ObjectDisposedException)
        {
            if (!stopToken.IsCancellationRequested)
                log.Warn("Listener on port {0} failed the TLS handshake for socket {1}: {2}", TlsPort, remote, e.Message);

            ssl?.Dispose();
            tcp.Dispose();
        }
        finally
        {
            Interlocked.Decrement(ref state.PendingHandshakes);
        }
    }

    private struct RuntimeState
    {
        public X509Certificate2? Certificate;
        public Thread? Thread;
        public Action? Stop;
        public int PendingHandshakes;
    }
}
