namespace Craftdig;

// Development-only issuer key shared between a local dev client (signs) and a local dev server (verifies).
// This is a throwaway key generated on the dev machine; it is never craftdig.io's production signing key,
// and the paths that trust it are gated behind dev-only flags that never enable in a production build.
public class DevIdentityKey(RSA rsa) : IDisposable
{
    public const string KeyId = "craftdig-dev-key";

    public static string DefaultPath => Path.Join(Path.GetTempPath(), "craftdig-dev-identity.pkcs8");
    public RSA Signer => rsa;
    public IdentitySigningKey PublicKey => new(KeyId, rsa.ExportParameters(false));

    public static DevIdentityKey LoadOrCreate(string path)
    {
        if (!File.Exists(path))
            WriteIfMissing(path);

        var rsa = RSA.Create(2048);

        try
        {
            rsa.ImportPkcs8PrivateKey(File.ReadAllBytes(path), out _);
            return new(rsa);
        }
        catch
        {
            rsa.Dispose();
            throw;
        }
    }

    public static Guid PlayerId(string name)
    {
        Span<byte> hash = stackalloc byte[32];
        SHA256.HashData(Encoding.UTF8.GetBytes($"craftdig-dev-identity:{name}"), hash);
        Span<byte> uuid = hash[..16];
        uuid[6] = (byte)((uuid[6] & 0x0F) | 0x40);
        uuid[8] = (byte)((uuid[8] & 0x3F) | 0x80);
        return new Guid(uuid, bigEndian: true);
    }

    public void Dispose() => rsa.Dispose();

    private static void WriteIfMissing(string path)
    {
        string tempPath = $"{path}.{Guid.NewGuid():N}.tmp";

        try
        {
            using var fresh = RSA.Create(2048);
            File.WriteAllBytes(tempPath, fresh.ExportPkcs8PrivateKey());
            File.Move(tempPath, path, overwrite: false);
        }
        catch (IOException)
        {
            // Another dev process created the key first; fall through and load the winner.
            if (File.Exists(tempPath))
                File.Delete(tempPath);
        }
    }
}
