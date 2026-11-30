namespace Craftdig;

[Player]
public class PlayerCraftingMenu(
    AppStyle s,
    DimensionCrafting crafting,
    PlayerEnt player,
    PlayerInventorySlot slot)
{
    public void Create(EntMut root)
    {
        int size = player.CraftGridSize;

        if (size == 3)
        {
            Node(root)
                .Mutate(s.LabelDark)
                .TextV("Crafting Table")
                .AlignmentV(Alignment.Horizontal);
        }

        Node(root, out var playerHor)
            .Mutate(s.HorizontalList)
            .InnerSizingV(InnerSizing.HorizontalWeight)
            .InnerSpacingV(s.ItemSpacingS)
            .SizeV((0, size == 3 ? s.SlotSize * 3 : 0))
            .SizeInnerMaxRelativeV(size == 2 ? s.Vertical : default)
            .SizeRelativeV(s.Horizontal)
            .SizeInnerSumRelativeV(default)
            .IsPostSizedV(true);
        {
            if (size == 2)
            {
                Node(playerHor, out var armorVert)
                    .Mutate(s.VerticalList)
                    .SizeInnerMaxRelativeV(s.Horizontal)
                    .SizeWeightTypeV(SizeWeightType.Self);

                for (int i = 0; i < Slots.ArmorCount; i++)
                    slot.Bind(armorVert, new(InventoryContainer.Armor, i));

                Node(playerHor)
                    .ColorV((0, 0, 0, 1))
                    .SizeV((s.SlotSize * 3, 0))
                    .SizeRelativeV(s.Vertical)
                    .IsPostSizedV(true)
                    .SizeWeightTypeV(SizeWeightType.Self);
            }

            Node(playerHor, out var craftingArea)
                .SizeRelativeV(s.Vertical)
                .IsPostSizedV(true);
            {
                var rowParent = craftingArea;

                if (size == 2)
                {
                    Node(craftingArea, out var personalCrafting)
                        .Mutate(s.VerticalList)
                        .SizeInnerMaxRelativeV(s.Horizontal)
                        .InnerSpacingV(s.ItemSpacingXS)
                        .AlignmentV(Alignment.Right | Alignment.Vertical);

                    Node(personalCrafting)
                        .Mutate(s.LabelDark)
                        .TextV("Crafting");

                    rowParent = personalCrafting;
                }

                Node(rowParent, out var craftingHor)
                    .Mutate(s.HorizontalList)
                    .SizeInnerMaxRelativeV(s.Vertical)
                    .InnerSpacingV(s.ItemSpacingS)
                    .AlignmentV(size == 2 ? Alignment.Left : Alignment.Center);

                Node(craftingHor, out var craftingVert)
                    .Mutate(s.VerticalList)
                    .SizeInnerMaxRelativeV(s.Horizontal)
                    .AlignmentV(Alignment.Vertical);
                {
                    for (int y = 0; y < size; y++)
                    {
                        Node(craftingVert, out var craftingGridHor)
                            .Mutate(s.HorizontalList)
                            .SizeInnerMaxRelativeV(s.Vertical);

                        for (int x = 0; x < size; x++)
                            slot.Bind(craftingGridHor, new(InventoryContainer.Craft, y * size + x));
                    }
                }

                Node(craftingHor)
                    .SizeRelativeV((0, 0))
                    .SizeV((s.SlotSize, s.SlotSize))
                    .AlignmentV(Alignment.Vertical)
                    .TextureV(s.ArrowTexture);

                slot.BindResult(craftingHor, () => crafting.Preview(player));
            }
        }
    }
}
