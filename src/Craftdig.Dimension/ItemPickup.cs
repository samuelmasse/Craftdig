namespace Craftdig;

public readonly record struct ItemPickup(Guid PlayerId, long StartTick)
{
    public const int Duration = 3;
}
