namespace Craftdig;

[Dimension]
public class DimensionInventoryTransfers(WorldModuleIndices modules)
{
    public InventoryApplyResult Distribute(IEntMut player, in InventoryOperation operation)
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

            if (address.Resolve(player) is not { } slots || !address.Allows(player, cursor.Item))
                return InventoryApplyResult.Rejected;

            if (Slots.Space(slots[address.Index], cursor.Item) <= 0)
                return InventoryApplyResult.Rejected;
        }

        int remaining = cursor.Count;

        for (var bits = spread.Mask; bits != 0; bits &= bits - 1)
        {
            var address = InventorySlot.FromBit((int)UInt128.TrailingZeroCount(bits));
            var slots = address.Resolve(player)!;
            var slot = slots[address.Index];
            int amount = spread.Addition(cursor, slot);
            slots[address.Index] = new(cursor.Item, slot.Count + amount);
            remaining -= amount;
        }

        player.Offhand = remaining == 0 ? default : new(cursor.Item, remaining);
        return InventoryApplyResult.Changed;
    }

    public InventoryApplyResult QuickMove(IEntMut player, InventorySlot source, SlotArray slots)
    {
        var stack = slots[source.Index];

        if (stack == default)
            return InventoryApplyResult.Accepted;

        InventoryContainer? destination = source.Container switch
        {
            InventoryContainer.HotBar => InventoryContainer.Inventory,
            InventoryContainer.Inventory => InventoryContainer.HotBar,
            _ => null,
        };
        int left = player.StationSlotCount > 0 && source.Container is InventoryContainer.Inventory or InventoryContainer.HotBar
            ? StoreInStation(player, stack)
            : Slots.Store(player, stack, destination);

        if (left == stack.Count)
            return InventoryApplyResult.Accepted;

        slots[source.Index] = left == 0 ? default : new(stack.Item, left);
        return InventoryApplyResult.Changed;
    }

    private static int StoreInStation(IEntMut player, ItemSlot stack)
    {
        var slots = player.StationSlots;
        int left = stack.Count;

        for (int pass = 0; pass < 2; pass++)
        {
            for (int i = 0; i < player.StationSlotCount && left > 0; i++)
            {
                var slot = slots[i];
                var address = new InventorySlot(InventoryContainer.Station, i);

                if ((slot == default) != (pass == 1) || !address.Allows(player, stack.Item))
                    continue;

                int add = Math.Min(left, Slots.Space(slot, stack.Item));

                if (add > 0)
                {
                    slots[i] = new(stack.Item, slot.Count + add);
                    left -= add;
                }
            }
        }

        return left;
    }

    public InventoryApplyResult SwapHotBar(IEntMut player, InventorySlot source, int index)
    {
        if ((uint)index >= Slots.HotBarCount || source.Resolve(player) is not { } slots)
            return InventoryApplyResult.Rejected;

        var from = slots[source.Index];
        var to = player.HotBarSlots[index];

        if (!source.Allows(player, to.Item))
            return InventoryApplyResult.Rejected;

        if (from == to)
            return InventoryApplyResult.Accepted;

        slots[source.Index] = to;
        player.HotBarSlots[index] = from;
        return InventoryApplyResult.Changed;
    }

    public InventoryApplyResult Gather(IEntMut player, int moduleIndex)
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

                if (address.Resolve(player) is not { } slots)
                    continue;

                var slot = slots[address.Index];

                if (slot.Item != cursor.Item || pass == 0 && slot.Count == limit)
                    continue;

                int take = Math.Min(limit - count, slot.Count);
                slots[address.Index] = take == slot.Count ? default : new(slot.Item, slot.Count - take);
                count += take;
            }
        }

        if (count == cursor.Count)
            return InventoryApplyResult.Accepted;

        player.Offhand = new(cursor.Item, count);
        return InventoryApplyResult.Changed;
    }

    private bool HasCursorItem(ItemSlot cursor, int moduleIndex) =>
        cursor != default && modules.Contains(moduleIndex) && modules[moduleIndex] == cursor.Item;
}
