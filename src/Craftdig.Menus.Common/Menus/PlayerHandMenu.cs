namespace Craftdig;

[Player]
public class PlayerHandMenu(RootUi ui, AppStyle s, PlayerInventoryGestures gestures)
{
    public void Create(EntMut root)
    {
        Node(root)
            .Mutate(s.Slot)
            .ColorV(default)
            .TextureV(null)
            .GetSlotValueF(() => gestures.Cursor)
            .OffsetF(() =>
            {
                var pos = ui.Mouse.Position - (s.SlotSize / 2, s.SlotSize / 2);
                return (Snap.Round(pos.X, s.ItemSpacingXS), Snap.Round(pos.Y, s.ItemSpacingXS));
            })
            .SizeF(() => gestures.Cursor == default ? (0, 0) : (s.SlotSize, s.SlotSize))
            .TextColorF(() => gestures.Cursor == default ? (0, 0, 0, 0) : s.TextColor);
    }
}
