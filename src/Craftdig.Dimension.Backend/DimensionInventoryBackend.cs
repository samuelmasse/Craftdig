namespace Craftdig;

[Dimension]
public class DimensionInventoryBackend(
    DimensionInventoryOperations operations,
    DimensionCrafting crafting,
    DimensionSelected selection,
    DimensionBlocks blocks,
    DimensionPlayerBag players,
    DimensionItemDrops drops)
{
    public InventoryApplyResult Apply(EntMutIdx player, in InventoryOperation operation)
    {
        CheckSession(player);

        if (operation.Kind == InventoryActionKind.CloseCrafting)
            return Close(player);

        if (operation.Kind == InventoryActionKind.OpenTable)
        {
            var loc = operation.Location;

            var direction = operation.Direction;
            float length = Vec3.Dot(direction, direction);

            if (!(length is >= 0.99f and <= 1.01f) || !CanUseTable(player, loc))
                return InventoryApplyResult.Rejected;

            if (selection.Select(player.Position, direction, 5)?.Loc != loc)
                return InventoryApplyResult.Rejected;
        }

        var result = operations.Apply(player, operation, out var dropped);

        if (dropped != default)
            drops.Toss(player, dropped.Item, dropped.Count);

        if (result == InventoryApplyResult.Changed)
            player.InventoryRevision++;

        return result;
    }

    public void Tick()
    {
        foreach (var player in players.Ents)
            CheckSession(player);
    }

    private void CheckSession(EntMutIdx player)
    {
        if (player.NeedsCraftRecovery || player.CraftGridSize == 3 && !CanUseTable(player, player.CraftTableLocation))
        {
            player.NeedsCraftRecovery = false;
            Close(player);
        }
    }

    public InventoryApplyResult Close(EntMutIdx player)
    {
        var result = crafting.Close(player, stack => drops.Toss(player, stack.Item, stack.Count));

        if (result == InventoryApplyResult.Changed)
            player.InventoryRevision++;

        return result;
    }

    private bool CanUseTable(EntMutIdx player, Vec3i loc) =>
        new Box3d(loc, (Vec3d)loc + Vec3d.One).DistanceSquaredTo(player.Position) <= 25 &&
        blocks.TryGet(loc, out var block) && block.IsCraftingTable;
}
