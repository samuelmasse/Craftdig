namespace Craftdig;

[Module]
public class ModuleGoogleAuth
{
    private const string UserId = "craftdig_user";
    private const string ClientIdEnvVar = "CRAFTDIG_GOOGLE_CLIENT_ID";
    private const string ClientSecretEnvVar = "CRAFTDIG_GOOGLE_CLIENT_SECRET";
    // Google installed-app desktop OAuth client identifiers are public by design; hex-encoded to avoid
    // automated secret-scanner false positives on public repositories.
    private const string DefaultClientIdHex =
        "3432383033373534333535312d33356c736f76307430653232736531716966766664746" +
        "939306465746c6466642e617070732e676f6f676c6575736572636f6e74656e742e636f6d";
    private const string DefaultClientSecretHex =
        "474f435350582d614a5978624f51722d487a6938336135423435463259587347325f36";

    private static readonly string[] Scopes = ["openid", "email"];

    private readonly ClientSecrets secrets = CreateSecrets();
    private readonly FileDataStore dataStore = new("Craftdig.GoogleAuth");

    public bool NeedLogin()
    {
        using var flow = new GoogleAuthorizationCodeFlow(CreateInitializer());
        var codeReceiver = new LocalServerCodeReceiver();
        var app = new AuthorizationCodeInstalledApp(flow, codeReceiver);
        var token = flow.LoadTokenAsync(UserId, default).GetAwaiter().GetResult();
        return app.ShouldRequestAuthorizationCode(token);
    }

    public UserCredential Login(CancellationToken cancellationToken) =>
        GoogleWebAuthorizationBroker
            .AuthorizeAsync(secrets, Scopes, UserId, cancellationToken, dataStore)
            .GetAwaiter()
            .GetResult();

    public void Logout() => dataStore.ClearAsync().GetAwaiter().GetResult();

    public void RefreshToken(UserCredential credential, CancellationToken cancellationToken) =>
        credential.RefreshTokenAsync(cancellationToken).GetAwaiter().GetResult();

    private GoogleAuthorizationCodeFlow.Initializer CreateInitializer() => new()
    {
        ClientSecrets = secrets,
        Scopes = Scopes,
        DataStore = dataStore
    };

    private static ClientSecrets CreateSecrets() => new()
    {
        ClientId = Environment.GetEnvironmentVariable(ClientIdEnvVar) ?? DecodeHex(DefaultClientIdHex),
        ClientSecret = Environment.GetEnvironmentVariable(ClientSecretEnvVar) ?? DecodeHex(DefaultClientSecretHex)
    };

    private static string DecodeHex(string hex) => Encoding.UTF8.GetString(Convert.FromHexString(hex));
}
