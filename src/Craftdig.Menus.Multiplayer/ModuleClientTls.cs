namespace Craftdig;

[Module]
public class ModuleClientTls(Log log)
{
    public SslStream Connect(TcpClient tcp, string host)
    {
        bool connectingToIp = IPAddress.TryParse(host, out _);
        var ssl = new SslStream(
            tcp.GetStream(),
            false,
            (_, _, chain, errors) => ValidateCertificate(host, connectingToIp, chain, errors));

        ssl.AuthenticateAsClient(new SslClientAuthenticationOptions
        {
            TargetHost = host,
            EnabledSslProtocols = SslProtocols.Tls13,
            CertificateRevocationCheckMode = X509RevocationMode.Online
        });

        log.Info(
            "TLS handshake succeeded with multiplayer host {0}; protocol: {1}, cipher: {2}",
            host,
            ssl.SslProtocol,
            ssl.NegotiatedCipherSuite);
        return ssl;
    }

    private bool ValidateCertificate(string host, bool connectingToIp, X509Chain? chain, SslPolicyErrors errors)
    {
        if (connectingToIp)
        {
            const SslPolicyErrors ignoredErrors =
                SslPolicyErrors.RemoteCertificateNameMismatch |
                SslPolicyErrors.RemoteCertificateChainErrors;

            if ((errors & ignoredErrors) != 0)
                log.Warn("Accepting TLS certificate without server identity verification for literal IP multiplayer host {0}", host);

            errors &= ~ignoredErrors;
        }

        if (errors == SslPolicyErrors.None)
            return true;

        if (errors == SslPolicyErrors.RemoteCertificateChainErrors && chain != null)
            return ValidateRevocationOnly(host, chain);

        log.Warn("Rejecting TLS certificate for multiplayer host {0}; policy errors: {1}", host, errors);
        return false;
    }

    private bool ValidateRevocationOnly(string host, X509Chain chain)
    {
        foreach (var status in chain.ChainStatus)
        {
            if (status.Status != X509ChainStatusFlags.NoError &&
                status.Status != X509ChainStatusFlags.RevocationStatusUnknown)
            {
                log.Warn("Rejecting TLS certificate for multiplayer host {0}; chain status: {1}", host, status.Status);
                return false;
            }
        }

        log.Warn("Accepting TLS certificate for multiplayer host {0} with revocation status unavailable", host);
        return true;
    }
}
