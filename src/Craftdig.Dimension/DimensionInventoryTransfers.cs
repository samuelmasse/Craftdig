namespace Craftdig;

[Dimension]
public class DimensionInventoryTransfers(WorldModuleIndices modules)
{
    public InventoryApplyResult Distribute(EntMutIdx player, in InventoryOperation operation)
    {
        var cursor = player.Offhand;
        var spread = new InventoryDistribution(operation.SlotMask, operation.Click);

        if (!HasCursorItem(cursor, operation.ModuleIndex) || spread.Count == 0 || spread.Count > cursor.Count)
            return InventoryApplyResult.Rejected;

        if (operation.Click is not (InventoryClick.Primary or InventoryClick.Secondary) || (spread.Mask >> InventorySlot.Count) != 0)
            return InventoryApplyResult.Rejected;

        // Validate every destination before changing any counts.
        for (var bits = spread.Mask; bits != 0; bits &= bits - 1)
        {
            var address = InventorySlot.FromBit((int)UInt128.TrailingZeroCount(bits));

            if (!address.IsValid(player) || !address.Allows(player, cursor.Item))
                return InventoryApplyResult.Rejected;

            if (Slots.Space(address.Read(player), cursor) <= 0)
                return InventoryApplyResult.Rejected;
        }

        int remaining = cursor.Count;

        for (var bits = spread.Mask; bits != 0; bits &= bits - 1)
        {
            var address = InventorySlot.FromBit((int)UInt128.TrailingZeroCount(bits));
            var slot = address.Read(player);
            int amount = spread.Addition(cursor, slot);
            address.Write(player, cursor.WithCount(slot.Count + amount));
            remaining -= amount;
        }

        player.Offhand = cursor.WithCount(remaining);
        return InventoryApplyResult.Changed;
    }

    public InventoryApplyResult QuickMove(EntMutIdx player, InventorySlot source)
    {
        var stack = source.Read(player);

        if (stack == default)
            return InventoryApplyResult.Accepted;

        int left;

        if (player.StationSlotCount > 0 && source.Container is InventoryContainer.Inventory or InventoryContainer.HotBar)
            left = StoreInStation(player, stack);
        else if (source.Container == InventoryContainer.HotBar)
            left = Slots.Store(player, stack, InventoryContainer.Inventory);
        else if (source.Container == InventoryContainer.Inventory)
            left = Slots.Store(player, stack, InventoryContainer.HotBar);
        else left = Slots.Store(player, stack);

        if (left == stack.Count)
            return InventoryApplyResult.Accepted;

        source.Write(player, stack.WithCount(left));
        return InventoryApplyResult.Changed;
    }

    public InventoryApplyResult SwapHotBar(EntMutIdx player, InventorySlot source, int index)
    {
        if ((uint)index >= Slots.HotBarCount || !source.IsValid(player))
            return InventoryApplyResult.Rejected;

        var from = source.Read(player);
        var to = Slots.Read(player.HotBarSlots, index);

        if (!source.Allows(player, to.Item))
            return InventoryApplyResult.Rejected;

        if (from == to)
            return InventoryApplyResult.Accepted;

        source.Write(player, to);
        Slots.WriteHotBar(player, index, from);
        return InventoryApplyResult.Changed;
    }

    public InventoryApplyResult Gather(EntMutIdx player, int moduleIndex)
    {
        var cursor = player.Offhand;

        if (!HasCursorItem(cursor, moduleIndex))
            return InventoryApplyResult.Rejected;

        int count = cursor.Count;
        int limit = cursor.Item.MaxStack;

        for (int pass = 0; pass < 2 && count < limit; pass++)
        {
            for (int i = 0; i < InventorySlot.Count && count < limit; i++)
            {
                var address = InventorySlot.FromBit(i);

                if (!address.IsValid(player))
                    continue;

                var slot = address.Read(player);

                if (slot.Item != cursor.Item || slot.Damage != cursor.Damage || pass == 0 && slot.Count == limit)
                    continue;

                int take = Math.Min(limit - count, slot.Count);
                address.Write(player, take == slot.Count ? default : slot.WithCount(slot.Count - take));
                count += take;
            }
        }

        if (count == cursor.Count)
            return InventoryApplyResult.Accepted;

        player.Offhand = cursor.WithCount(count);
        return InventoryApplyResult.Changed;
    }

    private int StoreInStation(EntMutIdx player, ItemSlot stack)
    {
        var existing = player.StationViewSlots;
        ItemSlot[]? updated = null;
        int left = stack.Count;

        for (int pass = 0; pass < 2; pass++)
        {
            for (int i = 0; i < player.StationSlotCount && left > 0; i++)
            {
                var slot = Slots.Read(updated ?? existing, i);
                var address = new InventorySlot(InventoryContainer.Station, i);

                if ((slot == default) != (pass == 1) || !address.Allows(player, stack.Item))
                    continue;

                int add = Math.Min(left, Slots.Space(slot, stack));

                if (add > 0)
                {
                    updated ??= Slots.Ensure(existing, Slots.DoubleChestCount);
                    updated[i] = stack.WithCount(slot.Count + add);
                    left -= add;
                }
            }
        }

        if (updated != null)
            player.StationViewSlots = updated;

        return left;
    }

    private bool HasCursorItem(ItemSlot cursor, int moduleIndex) =>
        cursor != default && modules.Contains(moduleIndex) && modules[moduleIndex] == cursor.Item;
}
