namespace Craftdig;

[Player]
public class PlayerSurvivalInventoryMenu(
    AppStyle s,
    PlayerEnt player,
    DimensionCrafting crafting,
    PlayerInventoryGestures gestures,
    PlayerStationMenu stationMenu,
    AppMenuTextures textures)
{
    public void Create(EntMut root)
    {
        gestures.Clear();
        bool furnace = player.OpenStation == StationKind.Furnace;
        float pixel = s.SlotSize / 18;
        Vec4 padding = furnace ? new Vec4(7, 6, 7, 7) * pixel : new Vec4(s.ItemSpacing);

        Node(root, out var vert)
            .Mutate(s.VerticalList)
            .SizeInnerMaxRelativeV(s.Horizontal)
            .PaddingV(padding)
            .InnerSpacingV(furnace ? 4 * pixel : s.ItemSpacing)
            .ColorV(furnace ? default : s.BoardColor)
            .TextureV(furnace ? textures["FurnacePanel"] : null)
            .IsSelectableV(true)
            .AlignmentV(Alignment.Center);

        if (player.OpenStation != StationKind.None)
            stationMenu.Create(vert);
        else CreateCrafting(vert, player.CraftGridSize);

        Node(vert, out var inventoryVert)
            .Mutate(s.VerticalList)
            .SizeInnerMaxRelativeV(s.Horizontal);
        for (int y = 0; y < Slots.InventoryRows; y++)
        {
            Node(inventoryVert, out var inventoryHor)
                .Mutate(s.HorizontalList)
                .SizeInnerMaxRelativeV(s.Vertical);

            for (int x = 0; x < Slots.HotBarCount; x++)
            {
                Vec2i loc = (x, y);

                Node(inventoryHor, out var square)
                    .Mutate(s.Button)
                    .Mutate(s.Slot)
                    .PlayerV(player);
                gestures.Bind(square, new(InventoryContainer.Inventory, loc.Y * Slots.HotBarCount + loc.X));
                {
                    Node(square)
                        .Mutate(s.SlotButton)
                        .Mutate(s.SlotTooltip)
                        .SlotV(square);
                }
            }
        }

        Node(vert, out var hotbar)
            .Mutate(s.HorizontalList)
            .SizeInnerMaxRelativeV(s.Vertical);
        for (int x = 0; x < Slots.HotBarCount; x++)
        {
            int i = x;

            Node(hotbar, out var square)
                .Mutate(s.Button)
                .Mutate(s.Slot)
                .PlayerV(player);
            gestures.Bind(square, new(InventoryContainer.HotBar, i));
            {
                Node(square)
                    .Mutate(s.SlotButton)
                    .Mutate(s.SlotTooltip)
                    .SlotV(square);
            }
        }
    }

    private void CreateCrafting(EntMut vert, int size)
    {
        if (size == 3)
        {
            Node(vert)
                .Mutate(s.LabelDark)
                .TextV("Crafting Table")
                .AlignmentV(Alignment.Horizontal);
        }

        Node(vert, out var playerHor)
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
                {
                    int x = i;

                    Node(armorVert, out var square)
                        .Mutate(s.Button)
                        .Mutate(s.Slot)
                        .PlayerV(player);
                    gestures.Bind(square, new(InventoryContainer.Armor, x));
                    {
                        Node(square)
                            .Mutate(s.SlotButton)
                            .Mutate(s.SlotTooltip)
                            .SlotV(square);
                    }
                }

                Node(playerHor, out var playerDisplay)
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
                        {
                            int index = y * size + x;

                            Node(craftingGridHor, out var square)
                                .Mutate(s.Button)
                                .Mutate(s.Slot)
                                .PlayerV(player);
                            gestures.Bind(square, new(InventoryContainer.Craft, index));
                            {
                                Node(square)
                                    .Mutate(s.SlotButton)
                                    .Mutate(s.SlotTooltip)
                                    .SlotV(square);
                            }
                        }
                    }
                }

                Node(craftingHor, out var arrow)
                    .SizeRelativeV((0, 0))
                    .SizeV((s.SlotSize, s.SlotSize))
                    .AlignmentV(Alignment.Vertical)
                    .TextureV(s.ArrowTexture);

                Node(craftingHor, out var output)
                    .Mutate(s.Button)
                    .Mutate(s.Slot)
                    .PlayerV(player)
                    .AlignmentV(Alignment.Vertical)
                    .GetSlotValueF(() => crafting.Preview(player));
                gestures.BindResult(output);
                {
                    Node(output)
                        .Mutate(s.SlotButton)
                        .Mutate(s.SlotTooltip)
                        .SlotV(output);
                }
            }
        }
    }
}
