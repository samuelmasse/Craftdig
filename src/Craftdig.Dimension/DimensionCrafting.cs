namespace Craftdig;

[Dimension]
public class DimensionCrafting(ModuleCraftingRecipes recipes)
{
    public ItemSlot Preview(IEntMut player)
    {
        int size = player.CraftGridSize;

        if (size is not (2 or 3))
            return default;

        Span<Ent> grid = stackalloc Ent[Slots.CraftCount];
        var slots = player.CraftSlots;

        for (int i = 0; i < size * size; i++)
            grid[i] = slots[i].Item;

        var recipe = recipes.Match(grid, size);
        return recipe == null ? default : new(recipe.Result, recipe.Count);
    }

    public InventoryApplyResult Take(IEntMut player, int? hotBar = null)
    {
        if (hotBar is < 0 or >= Slots.HotBarCount)
            return InventoryApplyResult.Rejected;

        var result = Preview(player);
        var destination = hotBar.HasValue ? player.HotBarSlots[hotBar.Value] : player.Offhand;

        if (result == default || Slots.Space(destination, result.Item) < result.Count)
            return InventoryApplyResult.Rejected;

        Consume(player, 1);
        var stack = new ItemSlot(result.Item, destination.Count + result.Count);

        if (hotBar.HasValue)
            player.HotBarSlots[hotBar.Value] = stack;
        else player.Offhand = stack;

        return InventoryApplyResult.Changed;
    }

    public InventoryApplyResult QuickCraft(IEntMut player)
    {
        var result = Preview(player);

        if (result == default)
            return InventoryApplyResult.Rejected;

        int room = 0;

        for (int i = 0; i < Slots.InventoryCount; i++)
            room += Slots.Space(player.InventorySlots[i], result.Item);

        for (int i = 0; i < Slots.HotBarCount; i++)
            room += Slots.Space(player.HotBarSlots[i], result.Item);

        int batches = room / result.Count;

        for (int i = 0; i < player.CraftGridSize * player.CraftGridSize; i++)
        {
            var input = player.CraftSlots[i];

            if (input != default)
                batches = Math.Min(batches, input.Count);
        }

        if (batches == 0)
            return InventoryApplyResult.Accepted;

        Slots.Store(player, new(result.Item, batches * result.Count));
        Consume(player, batches);
        return InventoryApplyResult.Changed;
    }

    private void Consume(IEntMut player, int batches)
    {
        var slots = player.CraftSlots;
        int count = player.CraftGridSize * player.CraftGridSize;

        for (int i = 0; i < count; i++)
        {
            var slot = slots[i];

            if (slot != default)
                slots[i] = slot.Count == batches ? default : new(slot.Item, slot.Count - batches);
        }
    }

    public InventoryApplyResult Open(IEntMut player, int size, Vec3i loc)
    {
        if (player.OpenSlotCount != 0)
            return InventoryApplyResult.Rejected;

        player.CraftGridSize = size;
        player.CraftTableLocation = loc;
        return InventoryApplyResult.Changed;
    }

    public InventoryApplyResult Close(IEntMut player, Action<ItemSlot>? overflow = null)
    {
        bool changed = player.OpenSlotCount != 0;
        var slots = player.CraftSlots;

        for (int i = 0; i < Slots.CraftCount; i++)
        {
            var slot = slots[i];

            if (slot == default)
                continue;

            Return(player, slot, overflow);
            slots[i] = default;
            changed = true;
        }

        if (player.Offhand != default)
        {
            Return(player, player.Offhand, overflow);
            player.Offhand = default;
            changed = true;
        }

        player.CraftGridSize = 0;
        player.OpenStation = StationKind.None;
        player.StationSlotCount = 0;
        player.FirstStationId = default;
        player.SecondStationId = default;
        player.CraftTableLocation = default;
        return changed ? InventoryApplyResult.Changed : InventoryApplyResult.Accepted;
    }

    private static void Return(IEntMut player, ItemSlot stack, Action<ItemSlot>? overflow)
    {
        int left = Slots.Store(player, stack);

        if (left > 0)
            overflow?.Invoke(new(stack.Item, left));
    }
}
