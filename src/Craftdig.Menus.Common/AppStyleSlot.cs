namespace Craftdig;

public partial class AppStyle
{
    public void Slot(EntMut ent) => Slot(ent, ItemSpacingXS);

    public void FurnaceOutputSlot(EntMut ent) => Slot(ent, SlotSize * 5 / 18);

    private void Slot(EntMut ent, float inset) => ent.Mutate()
        .Tag(nameof(Slot))
        .SizeV((SlotSize, SlotSize))
        .SizeRelativeV((0, 0))
        .ColorV(SlotColor)
        .TextureV(SlotTexture)
        .TextureColorV(null)
        .TextureSubSizeRelativeV(null)
        .TextureMarginV(default)
        .Mutate((ent) =>
        {
            NodesClear(ent);

            Node(ent, out var icon)
                .OffsetV((inset, inset))
                .SizeV((-inset * 2, -inset * 2))
                .OnDrawF(() =>
                {
                    var c = ent.GetSlotValueFV.Resolve()?.Invoke() ?? default;

                    if (c.Item == default || icon.SizeR.X <= 0 || icon.SizeR.Y <= 0)
                        return;

                    if (c.Item.ItemTexture is { } texture)
                        ui.Sprites.Draw(texture, icon.PositionR, icon.SizeR);
                    else c.Item.BlockItemIcon?.Draw(ui.Sprites, icon.PositionR, icon.SizeR);

                    if (c.Damage > 0)
                    {
                        float remaining = 1f - (float)c.Damage / c.Item.Durability;
                        var pixel = icon.SizeR / 16;
                        var origin = icon.PositionR + pixel * new Vec2(2, 13);
                        ui.Sprites.Draw(origin, pixel * new Vec2(13, 2), (0, 0, 0, 1));
                        int width = Math.Max(1, (int)MathF.Round(13 * remaining));
                        ui.Sprites.Draw(origin, pixel * new Vec2(width, 1), (1 - remaining, remaining, 0, 1));
                    }
                });

            Node(ent)
                .Mutate(Text)
                .SizeRelativeV((1, 1))
                .OffsetV((0, 0))
                .TextF(() =>
                {
                    var c = ent.GetSlotValueFV.Resolve()?.Invoke() ?? default;

                    if (c == default || c.Count == 1)
                        return string.Empty;

                    return text.Format("{0}", c.Count);
                })
                .TextOffsetV((-inset, inset))
                .TextAlignmentV(Alignment.Bottom | Alignment.Right);
        });

    public void SlotTooltip(EntMut ent) => ent.Mutate()
        .TooltipF(() => ent.SlotFV.Resolve().PlayerFV.Resolve().Offhand == default ?
            ent.SlotFV.Resolve().GetSlotValueFV.Resolve()?.Invoke().Item.Name : null);

    public void SlotButton(EntMut ent) => ent.Mutate()
        .Tag(nameof(SlotButton))
        .IsSelectableV(true)
        .ColorF(() => ent.IsHoveredR ? (1, 1, 1, 0.5f) : default)
        .OnPressF(() => ent.SlotFV.Resolve().InventoryClickFV.Resolve()?.Invoke(InventoryClick.Primary))
        .OnSecondaryPressF(() => ent.SlotFV.Resolve().InventoryClickFV.Resolve()?.Invoke(InventoryClick.Secondary));
}
