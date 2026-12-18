namespace Craftdig;

[Player]
public class PlayerInventoryDropController(
    RootUi ui,
    AppControls controls,
    PlayerEnt player,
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

            if (!paused)
            {
                if (controls.DropStack.WasRepeated)
                    DropItem(inv, InventoryClick.DropStack);
                else if (controls.DropItem.WasRepeated)
                    DropItem(inv, InventoryClick.DropOne);
            }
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

    private void DropItem(bool inv, InventoryClick click)
    {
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
