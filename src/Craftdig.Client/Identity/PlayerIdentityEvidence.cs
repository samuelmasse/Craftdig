namespace Craftdig;

public readonly record struct PlayerIdentityEvidence
{
    public required bool HasVerifiableTransport { get; init; }
    public required bool IdentityExpected { get; init; }
    public required bool PlayerKnown { get; init; }
    public required bool Invalid { get; init; }
    public required bool ProofSeen { get; init; }
    public required bool VerifiedRoundUsable { get; init; }
    public required long MonotonicNow { get; init; }
    public required DateTimeOffset UtcNow { get; init; }
    public long? VerifiedDeadline { get; init; }
    public DateTimeOffset? VerifiedTicketExpiresAt { get; init; }
    public DateTimeOffset? CurrentTicketExpiresAt { get; init; }

    public PlayerIdentityStatus Evaluate()
    {
        if (!HasVerifiableTransport)
            return PlayerIdentityStatus.Unverified;
        if (Invalid)
            return PlayerIdentityStatus.Invalid;

        if (VerifiedDeadline is { } deadline &&
            MonotonicNow <= deadline &&
            VerifiedTicketExpiresAt > UtcNow &&
            VerifiedRoundUsable)
            return PlayerIdentityStatus.Verified;

        if (VerifiedDeadline != null || ProofSeen || CurrentTicketExpiresAt <= UtcNow)
            return PlayerIdentityStatus.Stale;

        return CurrentTicketExpiresAt != null || (IdentityExpected && PlayerKnown)
            ? PlayerIdentityStatus.Pending
            : PlayerIdentityStatus.Unverified;
    }
}
