namespace Craftdig;

[App]
public class AppSlot(RootText text, RootUi ui, AppStyle s)
{
    public void Slot(EntMut ent) => Build(ent, s.ItemSpacingXS);

    public void FurnaceOutputSlot(EntMut ent) => Build(ent, s.SlotSize * 5 / 18);

    public void SlotTooltip(EntMut ent) => ent.Mutate()
        .TooltipF(() => ent.SlotFV.Resolve().PlayerFV.Resolve().Offhand == default
            ? ent.SlotFV.Resolve().GetSlotValueFV.Resolve()?.Invoke().Item.Name
            : null);

    public void SlotButton(EntMut ent) => ent.Mutate()
        .Tag(nameof(SlotButton))
        .IsSelectableV(true)
        .ColorF(() => ent.IsHoveredR ? (1, 1, 1, 0.5f) : default)
        .OnPressF(() => ent.SlotFV.Resolve().InventoryClickFV.Resolve()?.Invoke(InventoryClick.Primary))
        .OnSecondaryPressF(() => ent.SlotFV.Resolve().InventoryClickFV.Resolve()?.Invoke(InventoryClick.Secondary));

    private void Build(EntMut ent, float inset) => ent.Mutate()
        .Tag(nameof(Slot))
        .SizeV((s.SlotSize, s.SlotSize))
        .SizeRelativeV((0, 0))
        .ColorV(s.SlotColor)
        .TextureV(s.SlotTexture)
        .TextureColorV(null)
        .TextureSubSizeRelativeV(null)
        .TextureMarginV(default)
        .Mutate(target =>
        {
            NodesClear(target);

            Node(target, out var icon)
                .OffsetV((inset, inset))
                .SizeV((-inset * 2, -inset * 2))
                .OnDrawF(() => DrawIcon(target, icon));

            Node(target)
                .Mutate(s.Text)
                .SizeRelativeV((1, 1))
                .OffsetV((0, 0))
                .TextF(() => FormatCount(target))
                .TextOffsetV((-inset, inset))
                .TextAlignmentV(Alignment.Bottom | Alignment.Right);
        });

    private void DrawIcon(EntMut slot, EntMut icon)
    {
        var c = slot.GetSlotValueFV.Resolve()?.Invoke() ?? default;

        if (c.Item == default || icon.SizeR.X <= 0 || icon.SizeR.Y <= 0)
            return;

        if (c.Item.ItemTexture is { } texture)
            ui.Sprites.Draw(texture, icon.PositionR, icon.SizeR);
        else c.Item.BlockItemIcon?.Draw(ui.Sprites, icon.PositionR, icon.SizeR);

        if (c.Damage <= 0)
            return;

        float remaining = 1f - (float)c.Damage / c.Item.Durability;
        var pixel = icon.SizeR / 16;
        var origin = icon.PositionR + pixel * new Vec2(2, 13);
        ui.Sprites.Draw(origin, pixel * new Vec2(13, 2), (0, 0, 0, 1));
        int width = Math.Max(1, (int)MathF.Round(13 * remaining));
        ui.Sprites.Draw(origin, pixel * new Vec2(width, 1), (1 - remaining, remaining, 0, 1));
    }

    private ReadOnlySpan<char> FormatCount(EntMut slot)
    {
        var c = slot.GetSlotValueFV.Resolve()?.Invoke() ?? default;

        if (c == default || c.Count == 1)
            return string.Empty;

        return text.Format("{0}", c.Count);
    }
}
