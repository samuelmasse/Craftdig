namespace Craftdig;

[Player]
public class PlayerInventoryDropController(
    RootKeyboard keyboard,
    RootUi ui,
    PlayerEnt player,
    PlayerControls controls,
    IPlayerInventoryActions inventoryActions,
    PlayerInventoryGestures gestures)
{
    public void Clear() => gestures.Clear();

    public void Update(bool hidden, bool paused, bool inv)
    {
        if (!hidden)
        {
            if (inv)
                gestures.Update();

            if (!paused && controls.DropItem.Run())
                DropItem(inv);
        }

        if (!inv || hidden)
            gestures.Cancel();
    }

    public void DropCursor(bool inv, InventoryClick click)
    {
        if (!inv || player.Offhand == default)
            return;

        gestures.Cancel();
        inventoryActions.Submit(InventoryOperation.DropCursor(click));
    }

    private void DropItem(bool inv)
    {
        var control = keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl);
        var click = control ? InventoryClick.DropStack : InventoryClick.DropOne;

        if (!inv)
        {
            inventoryActions.Submit(InventoryOperation.ClickSlot(InventoryContainer.HotBar, player.HotBarIndex, click));
            return;
        }

        var slot = ui.Mouse.Hovered.SlotFV.Resolve();

        if (slot != default)
            slot.InventoryClickFV.Resolve()?.Invoke(click);
    }
}
