namespace Craftdig;

[Dimension]
public class DimensionInventoryBackend(DimensionInventoryOperations operations, DimensionItemDrops drops)
{
    public InventoryApplyResult Apply(EntMutIdx player, in InventoryOperation operation)
    {
        var result = operations.Apply(player, operation, out var dropped);

        if (dropped != default)
            drops.Toss(player, dropped);
        if (result == InventoryApplyResult.Changed)
            player.InventoryRevision++;

        return result;
    }
}
