namespace Craftdig;

public readonly record struct ServerPlayerCommand(Commands Type)
{
    public MovePlayerCommand Movement { get; init; }
    public InventoryActionCommand Inventory { get; init; }
    public Vec3i Location { get; init; }
}
