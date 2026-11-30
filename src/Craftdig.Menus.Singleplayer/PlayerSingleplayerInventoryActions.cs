namespace Craftdig;

[Player]
public class PlayerSingleplayerInventoryActions(
    DimensionInventoryBackend inventory,
    PlayerEnt player) : IPlayerInventoryActions
{
    public void Submit(InventoryOperation operation) => inventory.Apply(player, operation);
}
