namespace Craftdig;

[Player]
public class PlayerInventorySlot(
    AppStyle s,
    AppSlot slot,
    PlayerEnt player,
    PlayerInventoryGestures gestures)
{
    public void Bind(EntMut parent, InventorySlot address)
    {
        Node(parent, out var square)
            .Mutate(s.Button)
            .Mutate(slot.Slot)
            .PlayerV(player);
        gestures.Bind(square, address);
        AttachButton(square);
    }

    public void BindFurnace(EntMut parent, int index, Vec2 offset, float pixel, bool output)
    {
        Node(parent, out var square)
            .Mutate(s.Button)
            .Mutate(output ? slot.FurnaceOutputSlot : slot.Slot)
            .OffsetV(offset * pixel)
            .SizeV(new Vec2(output ? 26 : 18) * pixel)
            .PlayerV(player);
        gestures.Bind(square, new(InventoryContainer.Station, index));
        AttachButton(square);
    }

    public void BindResult(EntMut parent, Func<ItemSlot> preview)
    {
        Node(parent, out var output)
            .Mutate(s.Button)
            .Mutate(slot.Slot)
            .PlayerV(player)
            .AlignmentV(Alignment.Vertical)
            .GetSlotValueF(preview);
        gestures.BindResult(output);
        AttachButton(output);
    }

    public void BindCustom(EntMut parent, Func<ItemSlot> read, Action<InventoryClick> click)
    {
        Node(parent, out var square)
            .Mutate(s.Button)
            .Mutate(slot.Slot)
            .PlayerV(player)
            .GetSlotValueF(read)
            .InventoryClickF(click);
        AttachButton(square);
    }

    private void AttachButton(EntMut square) => Node(square)
        .Mutate(slot.SlotButton)
        .Mutate(slot.SlotTooltip)
        .SlotV(square);
}
