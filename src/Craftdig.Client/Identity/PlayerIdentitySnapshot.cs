namespace Craftdig;

public record PlayerIdentitySnapshot(
    Guid PlayerId,
    string? Username,
    PlayerIdentityStatus Status,
    bool EntPresent,
    string? DevelopmentName,
    bool IsOnline)
{
    public PlayerIdentitySnapshot(
        Guid playerId,
        string? username,
        PlayerIdentityStatus status,
        bool entPresent) : this(playerId, username, status, entPresent, null, false)
    {
    }
}
