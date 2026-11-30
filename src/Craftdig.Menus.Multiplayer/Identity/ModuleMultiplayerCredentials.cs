namespace Craftdig;

[Module]
public class ModuleMultiplayerCredentials(Log log, ModuleGoogleAuth googleAuth)
{
    private Thread? thread;
    private CancellationTokenSource? cts;
    private UserCredential? creds;
    private string? email;

    public bool NeedLogin => googleAuth.NeedLogin();
    public bool IsLoggingIn => thread?.IsAlive == true;
    public string? Email => Volatile.Read(ref email);

    public void StartLogin()
    {
        if (thread?.IsAlive == true)
            StopLogin();

        var localCts = new CancellationTokenSource();
        var token = localCts.Token;
        cts = localCts;
        thread = new(() => RunLogin(token))
        {
            IsBackground = true,
            Name = "Craftdig Google login",
        };
        thread.Start();
    }

    public void StopLogin()
    {
        cts?.Cancel();
        thread?.Join();
        cts?.Dispose();
        cts = null;
        thread = null;
    }

    public string GetFreshToken(CancellationToken cancellationToken)
    {
        var current = Volatile.Read(ref creds) ??
            throw new InvalidOperationException("Multiplayer credentials are not signed in.");

        googleAuth.RefreshToken(current, cancellationToken);
        return current.Token.IdToken;
    }

    public void Logout()
    {
        StopLogin();
        Volatile.Write(ref creds, null);
        Volatile.Write(ref email, null);
        googleAuth.Logout();
    }

    private void RunLogin(CancellationToken token)
    {
        try
        {
            var credential = googleAuth.Login(token);
            string parsedEmail = ReadEmailClaim(credential.Token.IdToken);
            Volatile.Write(ref creds, credential);
            Volatile.Write(ref email, parsedEmail);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
        }
        catch (Exception e)
        {
            log.Warn("Google login failed: {0}", e.Message);
        }
    }

    private static string ReadEmailClaim(string idToken)
    {
        int firstDot = idToken.IndexOf('.');
        int secondDot = firstDot >= 0 ? idToken.IndexOf('.', firstDot + 1) : -1;

        if (firstDot < 0 || secondDot <= firstDot + 1)
            throw new InvalidDataException("Google ID token does not contain a JWT payload.");

        byte[] payload = Base64Url.DecodeFromChars(idToken.AsSpan(firstDot + 1, secondDot - firstDot - 1));
        using var document = JsonDocument.Parse(payload);

        if (!document.RootElement.TryGetProperty("email", out var prop) || prop.GetString() is not { } value)
            throw new InvalidDataException("Google ID token does not contain an email claim.");

        return value;
    }
}
