namespace Craftdig;

[Player]
public class PlayerStationMenu(
    AppStyle s,
    PlayerEnt player,
    PlayerInventorySlot slot,
    PlayerFurnaceMenu furnaceMenu)
{
    public void Create(EntMut root)
    {
        if (player.OpenStation == StationKind.Furnace)
        {
            furnaceMenu.Create(root);
            return;
        }

        string title = player.StationSlotCount == Slots.DoubleChestCount ? "Large Chest" : "Chest";

        Node(root, out var panel)
            .Mutate(s.VerticalList)
            .SizeInnerMaxRelativeV(s.Horizontal)
            .InnerSpacingV(s.ItemSpacingXS)
            .AlignmentV(Alignment.Horizontal);
        {
            Node(panel)
                .Mutate(s.LabelDark)
                .TextV(title);

            for (int start = 0; start < player.StationSlotCount; start += Slots.HotBarCount)
            {
                Node(panel, out var row)
                    .Mutate(s.HorizontalList)
                    .SizeInnerMaxRelativeV(s.Vertical);

                for (int x = 0; x < Slots.HotBarCount; x++)
                    slot.Bind(row, new(InventoryContainer.Station, start + x));
            }
        }
    }
}
