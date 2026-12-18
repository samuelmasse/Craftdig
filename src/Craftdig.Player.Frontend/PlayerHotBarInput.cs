namespace Craftdig;

[Player]
public class PlayerHotBarInput(
    AppControls controls,
    PlayerEnt ent,
    IPlayerInventoryActions inventoryActions)
{
    public void Update()
    {
        int index = ent.HotBarIndex;

        for (int i = 0; i < Slots.HotBarCount; i++)
        {
            if (controls.HotBarSlot(i).WasPressed)
                index = i;
        }

        index += controls.HotBarCycle.DigitalStep;

        if (index < 0)
            index = Slots.HotBarCount - 1;
        if (index >= Slots.HotBarCount)
            index = 0;

        if (ent.HotBarIndex != index)
            inventoryActions.Submit(InventoryOperation.SelectHotBar(index));
    }
}
