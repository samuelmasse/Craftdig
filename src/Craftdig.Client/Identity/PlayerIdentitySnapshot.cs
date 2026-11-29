namespace Craftdig;

public sealed record PlayerIdentitySnapshot(
    Guid PlayerId,
    string? Username,
    PlayerIdentityStatus Status,
    bool EntPresent,
    string? DevelopmentName = null,
    bool IsOnline = false);
