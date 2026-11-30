namespace Craftdig;

[Player]
public class PlayerSurvivalInventoryMenu(
    AppStyle s,
    AppMenuTextures textures,
    PlayerEnt player,
    PlayerInventoryGestures gestures,
    PlayerInventorySlot slot,
    PlayerCraftingMenu craftingMenu,
    PlayerStationMenu stationMenu)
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
        else craftingMenu.Create(vert);

        Node(vert, out var inventoryVert)
            .Mutate(s.VerticalList)
            .SizeInnerMaxRelativeV(s.Horizontal);

        for (int y = 0; y < Slots.InventoryRows; y++)
        {
            Node(inventoryVert, out var inventoryHor)
                .Mutate(s.HorizontalList)
                .SizeInnerMaxRelativeV(s.Vertical);

            for (int x = 0; x < Slots.HotBarCount; x++)
                slot.Bind(inventoryHor, new(InventoryContainer.Inventory, y * Slots.HotBarCount + x));
        }

        Node(vert, out var hotbar)
            .Mutate(s.HorizontalList)
            .SizeInnerMaxRelativeV(s.Vertical);

        for (int x = 0; x < Slots.HotBarCount; x++)
            slot.Bind(hotbar, new(InventoryContainer.HotBar, x));
    }
}
