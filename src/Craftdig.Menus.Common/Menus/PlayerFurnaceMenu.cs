namespace Craftdig;

[Player]
public class PlayerFurnaceMenu(
    AppStyle s,
    AppMenuTextures textures,
    PlayerEnt player,
    PlayerInventorySlot slot)
{
    public void Create(EntMut root)
    {
        // The furnace header shares the inventory's 18-pixel slot pitch and seven-pixel left margin.
        float pixel = s.SlotSize / 18;
        var gauges = textures["FurnaceGauges"];

        int FlameHeight() => (player.FuelPercent * 14 + 99) / 100;
        int ArrowWidth() => player.CookPercent * 24 / 100;

        Node(root, out var panel)
            .SizeRelativeV((0, 0))
            .SizeV(new Vec2(162, 73) * pixel);
        {
            Node(panel)
                .Mutate(s.LabelDark)
                .OffsetV(new Vec2(52, -1) * pixel)
                .TextV("Furnace");

            for (int i = 0; i < Slots.FurnaceCount; i++)
            {
                bool output = i == Slots.FurnaceOutput;
                Vec2 offset = i switch { Slots.FurnaceInput => (48, 10), Slots.FurnaceFuel => (48, 46), _ => (104, 24) };
                slot.BindFurnace(panel, i, offset, pixel, output);
            }

            Node(panel, out var flame)
                .SizeRelativeV((0, 0))
                .OffsetV(new Vec2(49, 30) * pixel)
                .SizeV(new Vec2(14) * pixel)
                .TextureV(gauges)
                .TextureSubSizeV(new Vec2(14));
            {
                Node(flame)
                    .SizeRelativeV((0, 0))
                    .OffsetF(() => new Vec2(0, 14 - FlameHeight()) * pixel)
                    .SizeF(() => new Vec2(14, FlameHeight()) * pixel)
                    .TextureV(gauges)
                    .TextureSubPositionF(() => new Vec2(14, 14 - FlameHeight()))
                    .TextureSubSizeF(() => new Vec2(14, FlameHeight()));
            }

            Node(panel, out var arrow)
                .SizeRelativeV((0, 0))
                .OffsetV(new Vec2(72, 28) * pixel)
                .SizeV(new Vec2(24, 16) * pixel)
                .TextureV(gauges)
                .TextureSubPositionV((0, 14))
                .TextureSubSizeV((24, 16));
            {
                Node(arrow)
                    .SizeRelativeV((0, 0))
                    .SizeF(() => new Vec2(ArrowWidth(), 16) * pixel)
                    .TextureV(gauges)
                    .TextureSubPositionV((24, 14))
                    .TextureSubSizeF(() => new Vec2(ArrowWidth(), 16));
            }

            Node(panel)
                .Mutate(s.LabelDark)
                .OffsetV(new Vec2(0, 65) * pixel)
                .TextV("Inventory");
        }
    }
}
