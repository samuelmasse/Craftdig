namespace Craftdig;

public class IdentityTicketValidator(IdentityJwksCache jwks, Func<ServerContext, bool>? allowedContexts) : IDisposable
{
    public IdentityTicketValidator(IdentityJwksCache jwks) : this(jwks, null)
    {
    }

    public void Dispose() => jwks.Dispose();

    public ValidatedIdentityTicket? Validate(ReadOnlySpan<byte> rawTicket, out IdentityTicketFailure failure) =>
        ValidateCore(rawTicket, null, out failure, default);

    public ValidatedIdentityTicket? Validate(
        ReadOnlySpan<byte> rawTicket,
        out IdentityTicketFailure failure,
        CancellationToken cancellationToken) =>
        ValidateCore(rawTicket, null, out failure, cancellationToken);

    public ValidatedIdentityTicket? Validate(
        ReadOnlySpan<byte> rawTicket,
        ServerContext expectedContext,
        out IdentityTicketFailure failure) =>
        ValidateCore(rawTicket, expectedContext, out failure, default);

    public ValidatedIdentityTicket? Validate(
        ReadOnlySpan<byte> rawTicket,
        ServerContext expectedContext,
        out IdentityTicketFailure failure,
        CancellationToken cancellationToken) =>
        ValidateCore(rawTicket, expectedContext, out failure, cancellationToken);

    private ValidatedIdentityTicket? ValidateCore(
        ReadOnlySpan<byte> rawTicket,
        ServerContext? expectedContext,
        out IdentityTicketFailure failure,
        CancellationToken cancellationToken)
    {
        failure = IdentityTicketFailure.Invalid;

        if (!PlayerIdentityCommandCodec.IsCompactJwt(rawTicket))
            return null;

        byte[] ticketBytes = rawTicket.ToArray();

        try
        {
            if (!TryParse(ticketBytes, expectedContext, out var parsed, out failure))
                return null;

            var signingKey = jwks.GetKey(parsed.KeyId, cancellationToken);

            if (signingKey == null)
            {
                failure = IdentityTicketFailure.SigningKeyUnavailable;
                return null;
            }

            if (!signingKey.Value.VerifySha256(ticketBytes.AsSpan(0, parsed.SecondDot), parsed.Signature))
            {
                failure = IdentityTicketFailure.Signature;
                return null;
            }

            return parsed.ToValidated(ticketBytes);
        }
        catch (Exception e) when (e is ArgumentException or JsonException or FormatException or CryptographicException)
        {
            failure = IdentityTicketFailure.Invalid;
            return null;
        }
    }

    private bool TryParse(
        ReadOnlySpan<byte> rawTicket,
        ServerContext? expectedContext,
        [NotNullWhen(true)] out ParsedTicket? parsed,
        out IdentityTicketFailure failure)
    {
        parsed = null;
        failure = IdentityTicketFailure.Invalid;

        if (!TryDecodeSegments(rawTicket, out var headerBytes, out var payloadBytes, out var signatureBytes, out int secondDot))
            return false;

        using var headerDocument = JsonDocument.Parse(headerBytes, StrictJson.DocumentOptions);
        using var payloadDocument = JsonDocument.Parse(payloadBytes, StrictJson.DocumentOptions);
        var payload = payloadDocument.RootElement;

        if (!TryReadHeader(headerDocument.RootElement, out string? keyId) ||
            !TryReadIdentityClaims(payload, out var identity) ||
            !TryReadContextAndLifetime(payload, expectedContext, out var context, out failure))
            return false;

        failure = IdentityTicketFailure.None;
        parsed = new(keyId, secondDot, signatureBytes, identity, context);
        return true;
    }

    private static bool TryReadIdentityClaims(JsonElement payload, [NotNullWhen(true)] out IdentityClaims? claims)
    {
        claims = null;

        if (!StrictJson.HasPropertyCount(payload, 12) ||
            !StrictJson.TryGetString(payload, "iss", out string? issuer) || issuer != IdentityTicketFormat.Issuer ||
            !StrictJson.TryGetString(payload, "aud", out string? audience) || audience != IdentityTicketFormat.Audience ||
            !StrictJson.TryGetCanonicalInt64(payload, "ver", out long version) || version != IdentityTicketFormat.Version)
            return false;

        if (!StrictJson.TryGetCanonicalUuid(payload, "sub", out Guid playerId) ||
            !StrictJson.TryGetString(payload, "username", out string? username) || !IdentityTicketFormat.IsUsername(username) ||
            !StrictJson.TryGetCanonicalUuid(payload, "sid", out Guid sessionGuid) ||
            !SessionId.TryFromGuid(sessionGuid, out var sessionId) ||
            !StrictJson.TryGetCanonicalUuid(payload, "jti", out Guid ticketId))
            return false;

        claims = new(playerId, username, sessionId, ticketId);
        return true;
    }

    private bool TryReadContextAndLifetime(
        JsonElement payload,
        ServerContext? expectedContext,
        [NotNullWhen(true)] out ContextClaims? claims,
        out IdentityTicketFailure failure)
    {
        claims = null;
        failure = IdentityTicketFailure.Invalid;

        if (!StrictJson.TryGetCanonicalInt64(payload, "iat", out long issuedAtSeconds) ||
            !StrictJson.TryGetCanonicalInt64(payload, "nbf", out long notBeforeSeconds) ||
            !StrictJson.TryGetCanonicalInt64(payload, "exp", out long expiresAtSeconds) ||
            !StrictJson.TryGetUnique(payload, "server", out var server) ||
            !TryReadServerContext(server, out var serverContext) ||
            !StrictJson.TryGetUnique(payload, "cnf", out var confirmation) ||
            !TryReadPublicKey(confirmation, out var publicKey))
            return false;

        if (expectedContext != null ? serverContext != expectedContext : allowedContexts?.Invoke(serverContext) != true)
        {
            failure = IdentityTicketFailure.ContextNotAllowed;
            return false;
        }

        if (!TryReadLifetime(
                issuedAtSeconds,
                notBeforeSeconds,
                expiresAtSeconds,
                out var issuedAt,
                out var notBefore,
                out var expiresAt))
        {
            failure = IdentityTicketFailure.Lifetime;
            return false;
        }

        claims = new(serverContext, publicKey, issuedAt, notBefore, expiresAt);
        return true;
    }

    private static bool TryReadLifetime(
        long issuedAtSeconds,
        long notBeforeSeconds,
        long expiresAtSeconds,
        out DateTimeOffset issuedAt,
        out DateTimeOffset notBefore,
        out DateTimeOffset expiresAt)
    {
        notBefore = default;
        expiresAt = default;

        try
        {
            issuedAt = DateTimeOffset.FromUnixTimeSeconds(issuedAtSeconds);
            notBefore = DateTimeOffset.FromUnixTimeSeconds(notBeforeSeconds);
            expiresAt = DateTimeOffset.FromUnixTimeSeconds(expiresAtSeconds);
        }
        catch (ArgumentOutOfRangeException)
        {
            issuedAt = default;
            return false;
        }

        var now = DateTimeOffset.UtcNow;
        var skew = IdentityTicketFormat.ClockSkew;
        return issuedAt <= now + skew && notBefore >= issuedAt && notBefore <= now + skew &&
            expiresAt > notBefore && expiresAt >= now - skew && expiresAt > issuedAt &&
            expiresAt - issuedAt <= IdentityTicketFormat.MaximumLifetime;
    }

    private static bool TryReadServerContext(JsonElement value, [NotNullWhen(true)] out ServerContext? context)
    {
        context = null;
        return StrictJson.HasPropertyCount(value, 2) &&
            StrictJson.TryGetString(value, "host", out string? host) &&
            StrictJson.TryGetCanonicalInt64(value, "port", out long port) &&
            port is >= 1 and <= ushort.MaxValue &&
            ServerContext.TryParseCanonical(host, (int)port, out context);
    }

    private static bool TryReadPublicKey(JsonElement confirmation, out P256PublicKey publicKey)
    {
        publicKey = default;

        if (!StrictJson.HasPropertyCount(confirmation, 1) || !StrictJson.TryGetUnique(confirmation, "jwk", out var jwk) ||
            !StrictJson.HasPropertyCount(jwk, 4) ||
            !StrictJson.TryGetString(jwk, "kty", out string? keyType) || keyType != "EC" ||
            !StrictJson.TryGetString(jwk, "crv", out string? curve) || curve != "P-256" ||
            !StrictJson.TryGetString(jwk, "x", out string? xText) || !TryDecodeCoordinate(xText, out var x) ||
            !StrictJson.TryGetString(jwk, "y", out string? yText) || !TryDecodeCoordinate(yText, out var y))
            return false;

        return P256PublicKey.TryCreate(x, y, out publicKey);
    }

    private static bool TryDecodeCoordinate(string value, [NotNullWhen(true)] out byte[]? coordinate)
    {
        coordinate = null;
        return value.Length == 43 &&
            StrictJson.TryDecodeCanonicalBase64Url(value, out coordinate) &&
            coordinate.Length == P256PublicKey.CoordinateSize;
    }

    private static bool TryDecodeSegments(
        ReadOnlySpan<byte> rawTicket,
        [NotNullWhen(true)] out byte[]? headerBytes,
        [NotNullWhen(true)] out byte[]? payloadBytes,
        [NotNullWhen(true)] out byte[]? signatureBytes,
        out int secondDot)
    {
        headerBytes = null;
        payloadBytes = null;
        signatureBytes = null;
        secondDot = -1;
        int firstDot = rawTicket.IndexOf((byte)'.');
        int secondDotOffset = firstDot < 1 ? -1 : rawTicket[(firstDot + 1)..].IndexOf((byte)'.');

        if (secondDotOffset < 1)
            return false;

        secondDot = firstDot + 1 + secondDotOffset;
        return TryDecodeSegment(rawTicket[..firstDot], out headerBytes) &&
            TryDecodeSegment(rawTicket[(firstDot + 1)..secondDot], out payloadBytes) &&
            TryDecodeSegment(rawTicket[(secondDot + 1)..], out signatureBytes) &&
            signatureBytes.Length is >= 256 and <= 512;
    }

    private static bool TryReadHeader(JsonElement header, [NotNullWhen(true)] out string? keyId)
    {
        keyId = null;
        return StrictJson.HasPropertyCount(header, 3) &&
            StrictJson.TryGetString(header, "alg", out string? algorithm) && algorithm == IdentityTicketFormat.Algorithm &&
            StrictJson.TryGetString(header, "typ", out string? ticketType) && ticketType == IdentityTicketFormat.TicketType &&
            StrictJson.TryGetString(header, "kid", out keyId) && IdentityTicketFormat.IsKeyId(keyId);
    }

    private static bool TryDecodeSegment(ReadOnlySpan<byte> encoded, [NotNullWhen(true)] out byte[]? decoded) =>
        StrictJson.TryDecodeCanonicalBase64Url(Encoding.ASCII.GetString(encoded), out decoded);

    private record IdentityClaims(Guid PlayerId, string Username, SessionId SessionId, Guid TicketId);

    private record ContextClaims(
        ServerContext ServerContext,
        P256PublicKey PublicKey,
        DateTimeOffset IssuedAt,
        DateTimeOffset NotBefore,
        DateTimeOffset ExpiresAt);

    private record ParsedTicket(
        string KeyId,
        int SecondDot,
        byte[] Signature,
        IdentityClaims Identity,
        ContextClaims Context)
    {
        public ValidatedIdentityTicket ToValidated(byte[] ticketBytes) => new(
            ticketBytes,
            Identity.PlayerId,
            Identity.Username,
            Identity.SessionId,
            Context.ServerContext,
            Context.PublicKey,
            KeyId,
            Identity.TicketId,
            Context.IssuedAt,
            Context.NotBefore,
            Context.ExpiresAt);
    }
}
