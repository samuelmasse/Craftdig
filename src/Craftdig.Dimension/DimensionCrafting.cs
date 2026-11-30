namespace Craftdig;

[Dimension]
public class DimensionCrafting(ModuleCraftingRecipes recipes)
{
    public ItemSlot Preview(EntMutIdx player)
    {
        int size = player.CraftGridSize;

        if (size is not (2 or 3))
            return default;

        Span<Ent> grid = stackalloc Ent[Slots.CraftCount];
        var slots = player.CraftSlots;

        for (int i = 0; i < size * size; i++)
            grid[i] = Slots.Read(slots, i).Item;

        var recipe = recipes.Match(grid, size);
        return recipe == null ? default : new(recipe.Result, recipe.Count);
    }

    public InventoryApplyResult Take(EntMutIdx player) => TakeCore(player, null);

    public InventoryApplyResult Take(EntMutIdx player, int hotBar)
    {
        if (hotBar is < 0 or >= Slots.HotBarCount)
            return InventoryApplyResult.Rejected;

        return TakeCore(player, hotBar);
    }

    public InventoryApplyResult QuickCraft(EntMutIdx player)
    {
        var result = Preview(player);

        if (result == default)
            return InventoryApplyResult.Rejected;

        int room = 0;

        for (int i = 0; i < Slots.InventoryCount; i++)
            room += Slots.Space(Slots.Read(player.InventorySlots, i), result);

        for (int i = 0; i < Slots.HotBarCount; i++)
            room += Slots.Space(Slots.Read(player.HotBarSlots, i), result);

        int batches = room / result.Count;

        for (int i = 0; i < player.CraftGridSize * player.CraftGridSize; i++)
        {
            var input = Slots.Read(player.CraftSlots, i);

            if (input != default)
                batches = Math.Min(batches, input.Count);
        }

        if (batches == 0)
            return InventoryApplyResult.Accepted;

        Slots.Store(player, new(result.Item, batches * result.Count));
        Consume(player, batches);
        return InventoryApplyResult.Changed;
    }

    public InventoryApplyResult Open(EntMutIdx player, int size, Vec3i loc)
    {
        if (player.OpenSlotCount != 0)
            return InventoryApplyResult.Rejected;

        player.CraftGridSize = size;
        player.OpenContainerLocation = loc;
        return InventoryApplyResult.Changed;
    }

    public bool Clear(EntMutIdx player, List<ItemSlot>? overflow)
    {
        bool changed = player.CraftGridSize != 0;
        var craft = player.CraftSlots;
        bool clearedCraft = false;

        if (craft != null)
        {
            for (int i = 0; i < Slots.CraftCount && i < craft.Length; i++)
            {
                var slot = craft[i];

                if (slot == default)
                    continue;

                Return(player, slot, overflow);
                craft[i] = default;
                clearedCraft = true;
                changed = true;
            }

            if (clearedCraft)
                player.CraftSlots = craft;
        }

        if (player.Offhand != default)
        {
            Return(player, player.Offhand, overflow);
            player.Offhand = default;
            changed = true;
        }

        player.CraftGridSize = 0;
        player.OpenContainerLocation = default;
        return changed;
    }

    private InventoryApplyResult TakeCore(EntMutIdx player, int? hotBar)
    {
        var result = Preview(player);
        var destination = hotBar.HasValue ? Slots.Read(player.HotBarSlots, hotBar.Value) : player.Offhand;

        if (result == default || Slots.Space(destination, result) < result.Count)
            return InventoryApplyResult.Rejected;

        Consume(player, 1);
        var stack = new ItemSlot(result.Item, destination.Count + result.Count);

        if (hotBar.HasValue)
            Slots.WriteHotBar(player, hotBar.Value, stack);
        else player.Offhand = stack;

        return InventoryApplyResult.Changed;
    }

    private void Consume(EntMutIdx player, int batches)
    {
        var slots = player.CraftSlots;

        if (slots == null)
            return;

        int count = Math.Min(player.CraftGridSize * player.CraftGridSize, slots.Length);
        bool changed = false;

        for (int i = 0; i < count; i++)
        {
            var slot = slots[i];

            if (slot != default)
            {
                slots[i] = slot.WithCount(slot.Count - batches);
                changed = true;
            }
        }

        if (changed)
            player.CraftSlots = slots;
    }

    private void Return(EntMutIdx player, ItemSlot stack, List<ItemSlot>? overflow)
    {
        int left = Slots.Store(player, stack);

        if (left > 0)
            overflow?.Add(stack.WithCount(left));
    }
}
