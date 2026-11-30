namespace Craftdig;

[Dimension]
public class DimensionInventoryOperations(
    WorldModuleIndices moduleIndices,
    DimensionCrafting crafting,
    DimensionInventoryTransfers transfers)
{
    public InventoryApplyResult Apply(EntMutIdx ent, in InventoryOperation operation, out ItemSlot dropped)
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
                return crafting.Open(ent, 3, operation.Target.Location);
            case InventoryActionKind.OpenStation:
                return InventoryApplyResult.Accepted;
            case InventoryActionKind.TakeResult:
                return crafting.Take(ent);
            case InventoryActionKind.CloseContainer:
                return CloseContainer(ent, null);
        }

        if (operation.Kind == InventoryActionKind.SelectHotBar)
            return SelectHotBar(ent, operation.Slot);

        if (operation.Kind == InventoryActionKind.CreativeClick)
            return CreativeClick(ent, operation.ModuleIndex, operation.Click);

        var source = new InventorySlot(operation.Container, operation.Slot);

        if (operation.Kind != InventoryActionKind.Click || !source.IsValid(ent))
            return InventoryApplyResult.Rejected;

        return Click(ent, source, operation.Click, out dropped);
    }

    public InventoryApplyResult CloseContainer(EntMutIdx player, List<ItemSlot>? overflow)
    {
        bool changed = crafting.Clear(player, overflow);

        if (player.OpenStation != StationKind.None || player.StationSlotCount != 0)
        {
            player.OpenStation = StationKind.None;
            player.StationSlotCount = 0;
            player.FirstStationId = default;
            player.SecondStationId = default;
            player.FirstStationLocation = default;
            player.SecondStationLocation = default;
            player.CookPercent = 0;
            player.FuelPercent = 0;
            player.OpenContainerLocation = default;
            player.StationViewSlots = null;
            changed = true;
        }

        return changed ? InventoryApplyResult.Changed : InventoryApplyResult.Accepted;
    }

    private InventoryApplyResult Click(EntMutIdx ent, InventorySlot source, InventoryClick click, out ItemSlot dropped)
    {
        dropped = default;
        var slot = source.Read(ent);

        if (click == InventoryClick.QuickMove)
            return transfers.QuickMove(ent, source);

        if (click is InventoryClick.DropOne or InventoryClick.DropStack)
        {
            if (slot == default || !IsValid(slot))
                return InventoryApplyResult.Rejected;

            dropped = click == InventoryClick.DropStack ? slot : slot.WithCount(1);
            source.Write(ent, slot.WithCount(slot.Count - dropped.Count));
            return InventoryApplyResult.Changed;
        }

        var cursor = ent.Offhand;

        if (!source.Allows(ent, cursor.Item))
            return ClickRestrictedOutput(ent, source, slot, cursor, click);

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

        source.Write(ent, slot);
        ent.Offhand = cursor;
        return InventoryApplyResult.Changed;
    }

    private InventoryApplyResult ClickRestrictedOutput(
        EntMutIdx ent,
        InventorySlot source,
        ItemSlot slot,
        ItemSlot cursor,
        InventoryClick click)
    {
        if (source.Index != Slots.FurnaceOutput || slot == default || !Slots.CanStack(cursor, slot))
            return InventoryApplyResult.Rejected;

        int take = Math.Min(slot.Count, Slots.Space(cursor, slot));

        if (take <= 0 || click is not (InventoryClick.Primary or InventoryClick.Secondary))
            return InventoryApplyResult.Rejected;

        ent.Offhand = slot.WithCount(cursor.Count + take);
        source.Write(ent, slot.WithCount(slot.Count - take));
        return InventoryApplyResult.Changed;
    }

    private InventoryApplyResult DropCursor(EntMutIdx ent, InventoryClick click, out ItemSlot dropped)
    {
        var cursor = ent.Offhand;
        dropped = default;

        if (cursor == default || !IsValid(cursor) || click is not (InventoryClick.DropOne or InventoryClick.DropStack))
            return InventoryApplyResult.Rejected;

        dropped = click == InventoryClick.DropOne ? cursor.WithCount(1) : cursor;
        ent.Offhand = cursor.WithCount(cursor.Count - dropped.Count);
        return InventoryApplyResult.Changed;
    }

    private InventoryApplyResult CreativeClick(EntMutIdx ent, int moduleIndex, InventoryClick click)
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
            if (cursor.Item == item && cursor.Damage == 0 && cursor.Count < item.MaxStack)
                cursor = new(item, cursor.Count + 1);
            else if (cursor.Item != item || cursor.Damage != 0)
                cursor = new(item, 1);
        }
        else if (click == InventoryClick.Secondary)
        {
            if (cursor == default)
                cursor = new(item, 1);
            else if (cursor.Count == 1)
                cursor = default;
            else cursor = cursor.WithCount(cursor.Count - 1);
        }
        else return InventoryApplyResult.Rejected;

        if (cursor == previous)
            return InventoryApplyResult.Accepted;

        ent.Offhand = cursor;
        return InventoryApplyResult.Changed;
    }

    private InventoryApplyResult SelectHotBar(EntMutIdx ent, int slot)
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
        else if (slot.Item == cursor.Item && slot.Damage == cursor.Damage)
        {
            int give = Math.Min(cursor.Count, slot.Item.MaxStack - slot.Count);

            if (give == 0)
                return;

            slot = slot.WithCount(slot.Count + give);
            cursor = cursor.WithCount(cursor.Count - give);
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

            cursor = slot.WithCount(give);
            slot = slot.WithCount(slot.Count - give);
        }
        else if (slot == default || slot.Item == cursor.Item && slot.Damage == cursor.Damage)
        {
            if (slot.Count == cursor.Item.MaxStack)
                return;

            slot = cursor.WithCount(slot.Count + 1);
            cursor = cursor.WithCount(cursor.Count - 1);
        }
        else (slot, cursor) = (cursor, slot);
    }

    private bool IsValid(ItemSlot slot) => slot == default ||
        IsItem(slot.Item) && slot.Count > 0 && slot.Count <= slot.Item.MaxStack;

    private bool IsItem(Ent item) => item != default && item.MaxStack > 0;
}
