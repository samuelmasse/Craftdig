namespace Craftdig;

[Module]
public class ModuleIdentityTrust(Log log, AppDevIdentityConfig dev) : IdentityTicketValidator(BuildCache(log, dev))
{
    private const string JwksUrl = "https://craftdig.io/.well-known/jwks.json";

    private static IdentityJwksCache BuildCache(Log log, AppDevIdentityConfig dev)
    {
        if (!dev.Enabled)
            return new(log, JwksUrl);

        using var key = DevIdentityKey.LoadOrCreate(DevIdentityKey.DefaultPath);
        return IdentityJwksCache.Seeded(log, key.PublicKey);
    }
}
