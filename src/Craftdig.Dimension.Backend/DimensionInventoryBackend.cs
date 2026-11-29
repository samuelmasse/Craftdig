namespace Craftdig;

[Dimension]
public class DimensionInventoryBackend(
    DimensionInventoryOperations operations,
    DimensionCrafting crafting,
    DimensionSelected selection,
    DimensionBlocks blocks,
    DimensionPlayerBag players,
    DimensionStations stations,
    DimensionItemDrops drops)
{
    public InventoryApplyResult Apply(EntMutIdx player, in InventoryOperation operation)
    {
        CheckSession(player);

        if (operation.Kind == InventoryActionKind.CloseCrafting)
            return Close(player);

        if (operation.Kind is InventoryActionKind.OpenTable or InventoryActionKind.OpenStation)
        {
            var loc = operation.Location;

            var direction = operation.Direction;
            float length = Vec3.Dot(direction, direction);

            if (!(length is >= 0.99f and <= 1.01f) || player.OpenSlotCount != 0 || !WithinReach(player, loc))
                return InventoryApplyResult.Rejected;

            if (selection.Select(player.Position, direction, 5)?.Loc != loc)
                return InventoryApplyResult.Rejected;

            if (operation.Kind == InventoryActionKind.OpenStation)
            {
                if (!stations.Read(player, loc, true))
                    return InventoryApplyResult.Rejected;

                player.InventoryRevision++;
                return InventoryApplyResult.Changed;
            }

            if (!blocks.TryGet(loc, out var table) || !table.IsCraftingTable)
                return InventoryApplyResult.Rejected;
        }

        var result = operations.Apply(player, operation, out var dropped);

        if (dropped != default)
            drops.Toss(player, dropped.Item, dropped.Count);

        if (result == InventoryApplyResult.Changed)
        {
            if (player.OpenStation != StationKind.None)
                stations.Write(player);

            player.InventoryRevision++;
        }

        return result;
    }

    public void Tick()
    {
        foreach (var player in players.Ents)
            CheckSession(player);
    }

    private void CheckSession(EntMutIdx player)
    {
        var loc = player.CraftTableLocation;
        bool outOfReach = (player.CraftGridSize == 3 || player.OpenStation != StationKind.None) && !WithinReach(player, loc);
        bool invalidTable = player.CraftGridSize == 3 && (!blocks.TryGet(loc, out var block) || !block.IsCraftingTable);
        bool invalidStation = player.OpenStation != StationKind.None && !stations.Read(player, loc, false);

        if (player.NeedsCraftRecovery || outOfReach || invalidTable || invalidStation)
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

    private static bool WithinReach(EntMutIdx player, Vec3i loc) =>
        new Box3d(loc, (Vec3d)loc + Vec3d.One).DistanceSquaredTo(player.Position) <= 25;
}
