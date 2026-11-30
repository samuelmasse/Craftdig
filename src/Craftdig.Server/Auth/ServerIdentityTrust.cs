namespace Craftdig;

[Server]
public class ServerIdentityTrust(
    Log log,
    AppDevIdentityConfig dev,
    ServerConfig config,
    ServerPublicContexts publicContexts)
    : IdentityTicketValidator(BuildCache(log, config, dev), publicContexts.Allows)
{
    private static IdentityJwksCache BuildCache(Log log, ServerConfig config, AppDevIdentityConfig dev)
    {
        if (!dev.Enabled)
            return new(log, config.IdentityJwksUrl);

        using var key = DevIdentityKey.LoadOrCreate(DevIdentityKey.DefaultPath);
        return IdentityJwksCache.Seeded(log, key.PublicKey);
    }
}
