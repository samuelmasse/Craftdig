namespace Craftdig;

public readonly record struct WorldIdentityLedgerChange(
    bool Stored,
    Hash256? EvictedTicket,
    IReadOnlyList<Guid> InvalidPlayers)
{
    public static WorldIdentityLedgerChange None => new(false, null, []);

    public static WorldIdentityLedgerChange Invalidating(Guid first, Guid second) =>
        new(false, null, [first, second]);
}
