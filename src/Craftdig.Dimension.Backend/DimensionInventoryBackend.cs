namespace Craftdig;

[Dimension]
public class DimensionInventoryBackend(
    DimensionInventoryOperations operations,
    DimensionSelected selection,
    DimensionBlocks blocks,
    DimensionPlayerBag players,
    DimensionStations stations,
    DimensionItemDrops drops)
{
    private readonly List<ItemSlot> overflow = [];

    public InventoryApplyResult Apply(EntMutIdx player, in InventoryOperation operation)
    {
        bool invalidated = CheckSession(player);

        if (operation.Kind == InventoryActionKind.CloseContainer)
            return invalidated ? InventoryApplyResult.Accepted : Close(player);

        if (invalidated)
            return InventoryApplyResult.Rejected;

        if (operation.Kind is InventoryActionKind.OpenTable or InventoryActionKind.OpenStation)
            return OpenBlockContainer(player, operation);

        var result = operations.Apply(player, operation, out var dropped);

        if (dropped != default)
            drops.Toss(player, dropped);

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

    public InventoryApplyResult Close(EntMutIdx player)
    {
        var result = operations.CloseContainer(player, overflow);

        foreach (var stack in overflow)
            drops.Toss(player, stack);

        overflow.Clear();

        if (result == InventoryApplyResult.Changed)
            player.InventoryRevision++;

        return result;
    }

    private InventoryApplyResult OpenBlockContainer(EntMutIdx player, in InventoryOperation operation)
    {
        var loc = operation.Target.Location;
        var direction = operation.Target.Direction;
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

        var result = operations.Apply(player, operation, out _);

        if (result == InventoryApplyResult.Changed)
            player.InventoryRevision++;

        return result;
    }

    private bool CheckSession(EntMutIdx player)
    {
        var loc = player.OpenContainerLocation;
        bool outOfReach = (player.CraftGridSize == 3 || player.OpenStation != StationKind.None) && !WithinReach(player, loc);
        bool invalidTable = player.CraftGridSize == 3 && (!blocks.TryGet(loc, out var block) || !block.IsCraftingTable);
        bool invalidStation = player.OpenStation != StationKind.None && !stations.Read(player, loc, false);
        bool invalidated = outOfReach || invalidTable || invalidStation;

        if (player.NeedsCraftRecovery || invalidated)
        {
            player.NeedsCraftRecovery = false;
            Close(player);
        }

        return invalidated;
    }

    private bool WithinReach(EntMutIdx player, Vec3i loc) =>
        new Box3d(loc, (Vec3d)loc + Vec3d.One).DistanceSquaredTo(player.Position) <= 25;
}
