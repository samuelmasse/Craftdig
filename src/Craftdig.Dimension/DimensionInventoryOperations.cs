namespace Craftdig;

[Dimension]
public class DimensionInventoryOperations(WorldModuleIndices moduleIndices, DimensionCrafting crafting, DimensionInventoryTransfers transfers)
{
    public InventoryApplyResult Apply(IEntMut ent, in InventoryOperation operation, out ItemSlot dropped)
    {
        dropped = default;

        switch (operation.Kind)
        {
            case InventoryActionKind.DropCursor:
                return DropCursor(ent, operation.Click, out dropped);
            case InventoryActionKind.CraftToHotBar:
                return crafting.Take(ent, operation.HotBarSlot);
            case InventoryActionKind.Distribute:
                return transfers.Distribute(ent, operation);
            case InventoryActionKind.Gather:
                return transfers.Gather(ent, operation.ModuleIndex);
            case InventoryActionKind.SwapHotBar:
                return transfers.SwapHotBar(ent, new(operation.Container, operation.Slot), operation.HotBarSlot);
            case InventoryActionKind.QuickCraft:
                return crafting.QuickCraft(ent);
            case InventoryActionKind.OpenInventory:
                return crafting.Open(ent, 2, default);
            case InventoryActionKind.OpenTable:
                return crafting.Open(ent, 3, operation.Location);
            case InventoryActionKind.TakeResult:
                return crafting.Take(ent);
            case InventoryActionKind.CloseCrafting:
                return crafting.Close(ent);
        }

        if (operation.Kind == InventoryActionKind.SelectHotBar)
            return SelectHotBar(ent, operation.Slot);

        if (operation.Kind == InventoryActionKind.CreativeClick)
            return CreativeClick(ent, operation.ModuleIndex, operation.Click);

        var source = new InventorySlot(operation.Container, operation.Slot);

        if (operation.Kind != InventoryActionKind.Click || source.Resolve(ent) is not { } slots)
            return InventoryApplyResult.Rejected;

        return Click(ent, source, slots, operation.Click, out dropped);
    }

    private InventoryApplyResult Click(IEntMut ent, InventorySlot source, SlotArray slots, InventoryClick click, out ItemSlot dropped)
    {
        dropped = default;
        var slot = slots[source.Index];

        if (click == InventoryClick.QuickMove)
            return transfers.QuickMove(ent, source, slots);

        if (click is InventoryClick.DropOne or InventoryClick.DropStack)
        {
            if (slot == default || !IsValid(slot))
                return InventoryApplyResult.Rejected;

            dropped = click == InventoryClick.DropStack ? slot : new(slot.Item, 1);
            slots[source.Index] = slot.Count == dropped.Count ? default : new(slot.Item, slot.Count - dropped.Count);
            return InventoryApplyResult.Changed;
        }

        var cursor = ent.Offhand;
        if (!source.Allows(ent, cursor.Item))
        {
            if (source.Index != Slots.FurnaceOutput || slot == default || slot.Item != cursor.Item)
                return InventoryApplyResult.Rejected;

            int take = Math.Min(slot.Count, Slots.Space(cursor, slot.Item));

            if (take <= 0 || click is not (InventoryClick.Primary or InventoryClick.Secondary))
                return InventoryApplyResult.Rejected;

            ent.Offhand = new(slot.Item, cursor.Count + take);
            slots[source.Index] = slot.Count == take ? default : new(slot.Item, slot.Count - take);
            return InventoryApplyResult.Changed;
        }

        if (!IsValid(slot) || !IsValid(cursor))
            return InventoryApplyResult.Rejected;

        var previousSlot = slot;
        var previousCursor = cursor;
        if (click == InventoryClick.Primary)
            PrimaryClick(ref slot, ref cursor);
        else if (click == InventoryClick.Secondary)
            SecondaryClick(ref slot, ref cursor);
        else return InventoryApplyResult.Rejected;

        if (!IsValid(slot) || !IsValid(cursor))
            return InventoryApplyResult.Rejected;
        if (slot == previousSlot && cursor == previousCursor)
            return InventoryApplyResult.Accepted;

        slots[source.Index] = slot;
        ent.Offhand = cursor;
        return InventoryApplyResult.Changed;
    }

    private InventoryApplyResult DropCursor(IEntMut ent, InventoryClick click, out ItemSlot dropped)
    {
        var cursor = ent.Offhand;
        dropped = default;

        if (cursor == default || !IsValid(cursor) || click is not (InventoryClick.DropOne or InventoryClick.DropStack))
            return InventoryApplyResult.Rejected;

        dropped = click == InventoryClick.DropOne ? new(cursor.Item, 1) : cursor;
        ent.Offhand = cursor.Count == dropped.Count ? default : new(cursor.Item, cursor.Count - dropped.Count);
        return InventoryApplyResult.Changed;
    }

    private InventoryApplyResult CreativeClick(
        IEntMut ent,
        int moduleIndex,
        InventoryClick click)
    {
        if (!ent.IsCreativePlayer || !moduleIndices.Contains(moduleIndex))
            return InventoryApplyResult.Rejected;

        var item = moduleIndices[moduleIndex];
        if (!IsItem(item))
            return InventoryApplyResult.Rejected;

        var cursor = ent.Offhand;
        if (!IsValid(cursor))
            return InventoryApplyResult.Rejected;

        var previous = cursor;
        if (click == InventoryClick.Primary)
        {
            if (cursor.Item == item && cursor.Count < item.MaxStack)
                cursor = new(item, cursor.Count + 1);
            else if (cursor.Item != item)
                cursor = new(item, 1);
        }
        else if (click == InventoryClick.Secondary)
        {
            if (cursor == default)
                cursor = new(item, 1);
            else if (cursor.Count == 1)
                cursor = default;
            else cursor = new(cursor.Item, cursor.Count - 1);
        }
        else return InventoryApplyResult.Rejected;

        if (cursor == previous)
            return InventoryApplyResult.Accepted;

        ent.Offhand = cursor;
        return InventoryApplyResult.Changed;
    }

    private InventoryApplyResult SelectHotBar(IEntMut ent, int slot)
    {
        if (slot >= Slots.HotBarCount)
            return InventoryApplyResult.Rejected;
        if (ent.HotBarIndex == slot)
            return InventoryApplyResult.Accepted;

        ent.HotBarIndex = slot;
        return InventoryApplyResult.Changed;
    }

    private void PrimaryClick(ref ItemSlot slot, ref ItemSlot cursor)
    {
        if (cursor == default)
        {
            cursor = slot;
            slot = default;
        }
        else if (slot.Item == cursor.Item)
        {
            int give = Math.Min(cursor.Count, slot.Item.MaxStack - slot.Count);
            if (give == 0)
                return;

            slot = new(slot.Item, slot.Count + give);
            cursor = cursor.Count == give ? default : new(cursor.Item, cursor.Count - give);
        }
        else (slot, cursor) = (cursor, slot);
    }

    private void SecondaryClick(ref ItemSlot slot, ref ItemSlot cursor)
    {
        if (cursor == default)
        {
            int give = (slot.Count + 1) / 2;
            if (give == 0)
                return;

            cursor = new(slot.Item, give);
            slot = slot.Count == give ? default : new(slot.Item, slot.Count - give);
        }
        else if (slot.Item == default || slot.Item == cursor.Item)
        {
            if (slot.Count == cursor.Item.MaxStack)
                return;

            slot = new(cursor.Item, slot.Count + 1);
            cursor = cursor.Count == 1 ? default : new(cursor.Item, cursor.Count - 1);
        }
        else (slot, cursor) = (cursor, slot);
    }

    private bool IsValid(ItemSlot slot) => slot == default ||
        IsItem(slot.Item) && slot.Count > 0 && slot.Count <= slot.Item.MaxStack;

    private bool IsItem(Ent item) => item != default && item.MaxStack > 0;

}
