namespace Craftdig;

[Player]
public class PlayerCreativeInventoryMenu(
    AppStyle s,
    ModuleEnts ents,
    WorldModuleIndices moduleIndices,
    PlayerEnt player,
    PlayerInventoryGestures gestures,
    IPlayerInventoryActions inventoryActions)
{
    public void Create(EntMut root)
    {
        gestures.Clear();
        const int rows = 5;
        const int pageSize = rows * Slots.HotBarCount;
        var items = new List<ItemSlot>();
        int page = 0;

        foreach (var ent in ents.Span)
        {
            if (ent.MaxStack > 0)
                items.Add(new(ent, 1));
        }

        int pages = (items.Count + pageSize - 1) / pageSize;

        ItemSlot VisibleItem(int index)
        {
            int offset = page * pageSize + index;
            return offset < items.Count ? items[offset] : default;
        }

        Node(root, out var vert)
            .Mutate(s.VerticalList)
            .SizeInnerMaxRelativeV(s.Horizontal)
            .PaddingV((s.ItemSpacing, s.ItemSpacing, s.ItemSpacing, s.ItemSpacing))
            .InnerSpacingV(s.ItemSpacing)
            .ColorV(s.BoardColor)
            .IsSelectableV(true)
            .AlignmentV(Alignment.Center);

        Node(vert, out var header)
            .Mutate(s.HorizontalList)
            .InnerSpacingV(s.ItemSpacing)
            .SizeInnerMaxRelativeV(s.Vertical);
        {
            Node(header)
                .Mutate(s.LabelDark)
                .TextV("Items");

            if (pages > 1)
            {
                Node(header)
                    .Mutate(s.Button)
                    .SizeV((s.SlotSize, s.SlotSize / 2))
                    .SizeRelativeV(default)
                    .TextV("<")
                    .OnPressF(() => page = (page + pages - 1) % pages);

                Node(header)
                    .Mutate(s.LabelDark)
                    .TextF(() => $"{page + 1}/{pages}");

                Node(header)
                    .Mutate(s.Button)
                    .SizeV((s.SlotSize, s.SlotSize / 2))
                    .SizeRelativeV(default)
                    .TextV(">")
                    .OnPressF(() => page = (page + 1) % pages);
            }
        }

        Node(vert, out var blocksVert)
            .Mutate(s.VerticalList)
            .SizeInnerMaxRelativeV(s.Horizontal);
        for (int y = 0; y < rows; y++)
        {
            Node(blocksVert, out var blocksHor)
                .Mutate(s.HorizontalList)
                .SizeInnerMaxRelativeV(s.Vertical);

            for (int x = 0; x < Slots.HotBarCount; x++)
            {
                int index = y * Slots.HotBarCount + x;

                Node(blocksHor, out var square)
                    .Mutate(s.Button)
                    .Mutate(s.Slot)
                    .PlayerV(player)
                    .GetSlotValueF(() => VisibleItem(index))
                    .InventoryClickF(click =>
                    {
                        var item = VisibleItem(index).Item;
                        if (item != default && click is InventoryClick.Primary or InventoryClick.Secondary)
                            inventoryActions.Submit(InventoryOperation.ClickCreative(moduleIndices[item], click));
                    });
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
}
