namespace Craftdig;

[Player]
public class PlayerHotBarInput(
    RootMouse mouse,
    RootKeyboard keyboard,
    PlayerEnt ent,
    IPlayerInventoryActions inventoryActions)
{
    public void Update()
    {
        int index = ent.HotBarIndex;

        for (int i = 0; i < 9; i++)
        {
            if (keyboard.IsKeyPressed(Keys.D1 + i))
                index = i;
        }

        if (mouse.Wheel.Y < 0)
            index++;
        else if (mouse.Wheel.Y > 0)
            index--;

        if (index < 0)
            index = Slots.HotBarCount - 1;
        if (index >= Slots.HotBarCount)
            index = 0;

        if (ent.HotBarIndex != index)
            inventoryActions.Submit(InventoryOperation.SelectHotBar(index));
    }
}
