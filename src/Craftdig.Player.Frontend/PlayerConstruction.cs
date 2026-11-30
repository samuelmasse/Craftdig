namespace Craftdig;

[Player]
public class PlayerConstruction(
    RootMouse mouse,
    DimensionBlocks blocks,
    DimensionSelected selected,
    PlayerEnt ent,
    IPlayerInventoryActions inventory,
    PlayerViewModelAnimation viewModelAnimation)
{
    private bool reject = true;
    private int mainCooldown;
    private int secondaryCooldown;

    public void Reject() => reject = true;

    public void Tick()
    {
        if (mainCooldown > 0)
            mainCooldown--;

        if (secondaryCooldown > 0)
            secondaryCooldown--;

        if (reject || ent.OpenSlotCount != 0)
            return;

        var hand = Slots.Read(ent.HotBarSlots, ent.HotBarIndex).Item;

        if (mouse.IsMainDown())
        {
            if (!ent.IsCreativePlayer || mainCooldown == 0)
                ent.Construction = new() { Action = ConstructionAction.Remove };
            if (mainCooldown == 0)
            {
                viewModelAnimation.Primary();
                mainCooldown = 5;
            }
        }

        if ((hand.IsBuildable || hand.ToolKind == ToolKind.Hoe) &&
            mouse.IsSecondaryDown() &&
            secondaryCooldown <= 0 &&
            TargetMenu() == null)
        {
            ent.Construction = new() { Action = ConstructionAction.Use };
            viewModelAnimation.Secondary();
            secondaryCooldown = 4;
        }
    }

    private InventoryOperation? TargetMenu()
    {
        var target = selected.Select(ent.Position, ent.LookAt, 5);
        if (target is not { } hit || !blocks.TryGet(hit.Loc, out var block))
            return null;

        if (block.IsCraftingTable)
            return InventoryOperation.OpenTable(hit.Loc, ent.LookAt);

        return block.StationKind != StationKind.None ? InventoryOperation.OpenStation(hit.Loc, ent.LookAt) : null;
    }

    public void Input()
    {
        if (!reject && mouse.IsSecondaryPressed() && TargetMenu() is { } operation)
        {
            viewModelAnimation.Secondary();
            inventory.Submit(operation);
            Reject();
        }

        if (!mouse.IsMainDown())
            mainCooldown = 0;

        if (!mouse.IsSecondaryDown())
            secondaryCooldown = 0;

        if (!mouse.IsMainDown() && !mouse.IsSecondaryDown())
            reject = false;
    }
}
