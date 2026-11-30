namespace Craftdig;

// Development-only local issuer: signs a real v1 multiplayer ticket with the dev key so the normal
// client and server verification paths run unchanged. Never registered in a production build.
public class DevIdentityTicketIssuer(DevIdentityKey key)
{
    public byte[] Issue(
        Guid playerId,
        string username,
        SessionId sessionId,
        ServerContext context,
        P256PublicKey publicKey,
        DateTimeOffset issuedAt,
        TimeSpan lifetime)
    {
        string header = JsonSerializer.Serialize(new
        {
            alg = IdentityTicketFormat.Algorithm,
            kid = DevIdentityKey.KeyId,
            typ = IdentityTicketFormat.TicketType,
        });
        string claims = SerializeClaims(playerId, username, sessionId, context, publicKey, issuedAt, lifetime);
        string encodedHeader = Base64Url.EncodeToString(Encoding.UTF8.GetBytes(header));
        string encodedClaims = Base64Url.EncodeToString(Encoding.UTF8.GetBytes(claims));
        string signingInput = $"{encodedHeader}.{encodedClaims}";
        byte[] signature = key.Signer.SignData(
            Encoding.ASCII.GetBytes(signingInput),
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);
        return Encoding.ASCII.GetBytes($"{signingInput}.{Base64Url.EncodeToString(signature)}");
    }

    private static string SerializeClaims(
        Guid playerId,
        string username,
        SessionId sessionId,
        ServerContext context,
        P256PublicKey publicKey,
        DateTimeOffset issuedAt,
        TimeSpan lifetime)
    {
        byte[] xBytes = new byte[Hash256.Size];
        byte[] yBytes = new byte[Hash256.Size];
        publicKey.X.TryWrite(xBytes);
        publicKey.Y.TryWrite(yBytes);

        return JsonSerializer.Serialize(new
        {
            iss = IdentityTicketFormat.Issuer,
            aud = IdentityTicketFormat.Audience,
            sub = playerId.ToString("D"),
            username,
            ver = IdentityTicketFormat.Version,
            sid = sessionId.Value.ToString("D"),
            jti = Guid.NewGuid().ToString("D"),
            iat = issuedAt.ToUnixTimeSeconds(),
            nbf = issuedAt.ToUnixTimeSeconds(),
            exp = issuedAt.Add(lifetime).ToUnixTimeSeconds(),
            server = new { host = context.Host, port = (int)context.Port },
            cnf = new
            {
                jwk = new
                {
                    kty = "EC",
                    crv = "P-256",
                    x = Base64Url.EncodeToString(xBytes),
                    y = Base64Url.EncodeToString(yBytes),
                },
            },
        });
    }
}
