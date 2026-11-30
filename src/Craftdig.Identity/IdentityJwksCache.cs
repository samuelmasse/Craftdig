namespace Craftdig;

public class IdentityJwksCache(Log log, string endpointUrl) : IDisposable
{
    private const int MaxJwksBytes = 64 * 1024;
    private const int RequiredKeyCount = 1;
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan DefaultFreshness = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan MaximumFreshness = TimeSpan.FromHours(1);
    private static readonly TimeSpan MaximumStalePeriod = TimeSpan.FromHours(1);
    private static readonly TimeSpan MinimumRefreshInterval = TimeSpan.FromSeconds(30);
    private static readonly string[] PrivateKeyProperties = ["d", "p", "q", "dp", "dq", "qi", "oth"];

    private readonly HttpClient http = new();
    private readonly SemaphoreSlim refreshGate = new(1, 1);
    private readonly Lock gate = new();
    private readonly Uri endpoint = ParseEndpoint(endpointUrl);
    private CacheState state = new()
    {
        Keys = new Dictionary<string, IdentitySigningKey>(StringComparer.Ordinal),
        FreshUntil = DateTimeOffset.MinValue,
        StaleUntil = DateTimeOffset.MinValue,
        NextRefreshAt = DateTimeOffset.MinValue,
        NextEarlyRefreshAt = DateTimeOffset.MinValue,
    };

    // Dev-only or seeded cache permanently populated with a single trusted key and no network fetch.
    public static IdentityJwksCache Seeded(Log log, IdentitySigningKey key)
    {
        var cache = new IdentityJwksCache(log, "https://craftdig.io/.well-known/jwks.json");
        cache.state.Keys = new Dictionary<string, IdentitySigningKey>(StringComparer.Ordinal) { [key.KeyId] = key };
        cache.state.FreshUntil = DateTimeOffset.MaxValue;
        cache.state.StaleUntil = DateTimeOffset.MaxValue;
        return cache;
    }

    public static IReadOnlyDictionary<string, IdentitySigningKey> ParseKeys(string json)
    {
        using var document = JsonDocument.Parse(json, StrictJson.DocumentOptions);
        var root = document.RootElement;

        if (!StrictJson.TryGetUnique(root, "keys", out var keysElement) ||
            keysElement.ValueKind != JsonValueKind.Array ||
            keysElement.GetArrayLength() != RequiredKeyCount)
            throw new InvalidDataException("Identity JWKS must contain exactly one signing key.");

        var fetchedKeys = new Dictionary<string, IdentitySigningKey>(StringComparer.Ordinal);

        foreach (var entry in keysElement.EnumerateArray())
        {
            if (TryParseKey(entry, out var signingKey) && !fetchedKeys.TryAdd(signingKey.KeyId, signingKey))
                throw new InvalidDataException("Identity JWKS contains an invalid or duplicate signing key.");
        }

        if (fetchedKeys.Count != RequiredKeyCount)
            throw new InvalidDataException("Identity JWKS contains no usable public RS256 signing key.");

        return fetchedKeys;
    }

    public IdentitySigningKey? GetKey(string keyId) => GetKey(keyId, default);

    public IdentitySigningKey? GetKey(string keyId, CancellationToken cancellationToken) =>
        GetKeyAsync(keyId, cancellationToken).GetAwaiter().GetResult();

    public void Dispose()
    {
        http.Dispose();
        refreshGate.Dispose();
    }

    private async Task<IdentitySigningKey?> GetKeyAsync(string keyId, CancellationToken cancellationToken)
    {
        var (key, earlyRefresh, needsRefresh) = Decide(keyId);

        if (earlyRefresh != null)
            return await ResolveAfterEarlyRefreshAsync(keyId, earlyRefresh, cancellationToken).ConfigureAwait(false);
        if (!needsRefresh)
            return key;

        return await RefreshAndResolveAsync(keyId, cancellationToken).ConfigureAwait(false);
    }

    private (IdentitySigningKey? Key, Task? EarlyRefresh, bool NeedsRefresh) Decide(string keyId)
    {
        var now = DateTimeOffset.UtcNow;

        lock (gate)
        {
            bool found = state.Keys.TryGetValue(keyId, out var cached);

            if (now < state.FreshUntil)
            {
                if (found)
                    return (cached, null, false);
                if (state.EarlyRefreshTask != null)
                    return (null, state.EarlyRefreshTask, false);
                if (now >= state.NextEarlyRefreshAt)
                {
                    state.NextEarlyRefreshAt = now + MinimumRefreshInterval;
                    state.EarlyRefreshTask = RefreshEarlyAsync(state.FreshUntil);
                    return (null, state.EarlyRefreshTask, false);
                }

                return (null, null, false);
            }

            if (now < state.NextRefreshAt)
                return (found && now < state.StaleUntil ? cached : null, null, false);

            return (null, null, true);
        }
    }

    private async Task<IdentitySigningKey?> ResolveAfterEarlyRefreshAsync(
        string keyId,
        Task earlyRefresh,
        CancellationToken cancellationToken)
    {
        await earlyRefresh.WaitAsync(cancellationToken).ConfigureAwait(false);

        lock (gate)
        {
            return DateTimeOffset.UtcNow < state.StaleUntil && state.Keys.TryGetValue(keyId, out var refreshed)
                ? refreshed
                : null;
        }
    }

    private async Task<IdentitySigningKey?> RefreshAndResolveAsync(string keyId, CancellationToken cancellationToken)
    {
        await refreshGate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            var now = DateTimeOffset.UtcNow;

            lock (gate)
            {
                bool found = state.Keys.TryGetValue(keyId, out var cached);

                if (now < state.FreshUntil)
                    return found ? cached : null;
                if (now < state.NextRefreshAt)
                    return found && now < state.StaleUntil ? cached : null;

                state.NextRefreshAt = now + MinimumRefreshInterval;
            }

            return await FetchAndInstallAsync(keyId, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            refreshGate.Release();
        }
    }

    private async Task<IdentitySigningKey?> FetchAndInstallAsync(string keyId, CancellationToken cancellationToken)
    {
        try
        {
            var fetched = await FetchAsync(cancellationToken).ConfigureAwait(false);

            lock (gate)
            {
                Install(fetched);
                return state.Keys.TryGetValue(keyId, out var refreshed) ? refreshed : null;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception e) when (IsRefreshFailure(e))
        {
            log.Warn("Identity JWKS refresh failed", e);

            lock (gate)
            {
                if (state.Keys.TryGetValue(keyId, out var stale) && DateTimeOffset.UtcNow < state.StaleUntil)
                {
                    log.Warn("Identity signing key {0} is using the stale JWKS cache after refresh failure", keyId);
                    return stale;
                }

                log.Warn("Identity signing key {0} is unavailable after JWKS refresh failure", keyId);
                return null;
            }
        }
    }

    private async Task RefreshEarlyAsync(DateTimeOffset observedFreshUntil)
    {
        // Yield so the finally below can never clear EarlyRefreshTask before Decide assigns it.
        await Task.Yield();
        bool acquired = false;

        try
        {
            await refreshGate.WaitAsync().ConfigureAwait(false);
            acquired = true;

            lock (gate)
            {
                if (state.FreshUntil != observedFreshUntil)
                    return;
            }

            try
            {
                var fetched = await FetchAsync(default).ConfigureAwait(false);

                lock (gate)
                    Install(fetched);
            }
            catch (Exception e) when (IsRefreshFailure(e))
            {
                log.Warn("Identity JWKS early key refresh failed", e);
            }
        }
        finally
        {
            lock (gate)
                state.EarlyRefreshTask = null;

            if (acquired)
                refreshGate.Release();
        }
    }

    private void Install(JwksFetch fetched)
    {
        state.Keys = fetched.Keys;
        state.FreshUntil = fetched.FreshUntil;
        state.StaleUntil = fetched.StaleUntil;
        state.NextEarlyRefreshAt = DateTimeOffset.UtcNow + MinimumRefreshInterval;
        log.Info(
            "Installed {0} Identity signing key(s); fresh for {1:N0}s and stale fallback for {2:N0}s",
            state.Keys.Count,
            Math.Max(0, (state.FreshUntil - DateTimeOffset.UtcNow).TotalSeconds),
            Math.Max(0, (state.StaleUntil - state.FreshUntil).TotalSeconds));
    }

    private async Task<JwksFetch> FetchAsync(CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(RequestTimeout);
        using var request = new HttpRequestMessage(HttpMethod.Get, endpoint);
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        if (response.Content.Headers.ContentLength > MaxJwksBytes)
            throw new InvalidDataException("Identity JWKS response exceeded its size limit.");

        await response.Content.LoadIntoBufferAsync(MaxJwksBytes, timeout.Token).ConfigureAwait(false);
        string json = await response.Content.ReadAsStringAsync(timeout.Token).ConfigureAwait(false);
        var fetchedKeys = ParseKeys(json);

        var fetchedAt = DateTimeOffset.UtcNow;
        var freshness = response.Headers.CacheControl?.MaxAge ??
            (response.Content.Headers.Expires is { } expires ? expires - fetchedAt : DefaultFreshness);

        if (freshness < TimeSpan.Zero)
            freshness = TimeSpan.Zero;
        if (freshness > MaximumFreshness)
            freshness = MaximumFreshness;

        var fetchedFreshUntil = fetchedAt + freshness;
        return new(fetchedKeys, fetchedFreshUntil, fetchedFreshUntil + MaximumStalePeriod);
    }

    private static bool TryParseKey(JsonElement key, out IdentitySigningKey signingKey)
    {
        signingKey = default;

        if (key.ValueKind != JsonValueKind.Object)
            return false;

        foreach (string privateProperty in PrivateKeyProperties)
        {
            if (key.TryGetProperty(privateProperty, out _))
                return false;
        }

        if (!StrictJson.TryGetString(key, "kty", out string? kty) || kty != "RSA" ||
            !StrictJson.TryGetString(key, "kid", out string? kid) || !IdentityTicketFormat.IsKeyId(kid) ||
            !StrictJson.TryGetString(key, "n", out string? n) ||
            !StrictJson.TryGetString(key, "e", out string? e))
            return false;

        if (StrictJson.TryGetUnique(key, "use", out var use) &&
            (use.ValueKind != JsonValueKind.String || use.GetString() != "sig"))
            return false;

        if (StrictJson.TryGetUnique(key, "alg", out var alg) &&
            (alg.ValueKind != JsonValueKind.String || alg.GetString() != IdentityTicketFormat.Algorithm))
            return false;

        if (!StrictJson.TryDecodeCanonicalBase64Url(n, out byte[]? modulus) ||
            !StrictJson.TryDecodeCanonicalBase64Url(e, out byte[]? exponent))
            return false;

        if (modulus.Length is < 256 or > 512 || exponent.Length is < 1 or > 8 ||
            exponent[0] == 0 || (exponent[^1] & 1) == 0)
            throw new InvalidDataException("Identity JWKS contains an invalid or duplicate signing key.");

        var parameters = new RSAParameters { Modulus = modulus, Exponent = exponent };
        signingKey = new(kid, parameters);
        return true;
    }

    private static bool IsRefreshFailure(Exception e) => e is
        HttpRequestException or
        TaskCanceledException or
        JsonException or
        InvalidDataException or
        ArgumentException;

    private static Uri ParseEndpoint(string value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps ||
            string.IsNullOrEmpty(uri.Host) ||
            !string.IsNullOrEmpty(uri.UserInfo) ||
            !string.IsNullOrEmpty(uri.Query) ||
            !string.IsNullOrEmpty(uri.Fragment))
            throw new InvalidDataException("The Identity JWKS URL must be an absolute HTTPS URL without user info, query, or fragment.");

        return uri;
    }

    private struct CacheState
    {
        public IReadOnlyDictionary<string, IdentitySigningKey> Keys;
        public DateTimeOffset FreshUntil;
        public DateTimeOffset StaleUntil;
        public DateTimeOffset NextRefreshAt;
        public DateTimeOffset NextEarlyRefreshAt;
        public Task? EarlyRefreshTask;
    }

    private record JwksFetch(
        IReadOnlyDictionary<string, IdentitySigningKey> Keys,
        DateTimeOffset FreshUntil,
        DateTimeOffset StaleUntil);
}
