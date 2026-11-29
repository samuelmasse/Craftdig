namespace Craftdig;

[Player]
public class PlayerConstruction(
    RootMouse mouse,
    PlayerEnt ent,
    DimensionSelected selected,
    DimensionBlocks blocks,
    PlayerInventoryActions inventory,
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

        if (reject || ent.CraftGridSize != 0)
            return;

        var hand = ent.HotBarSlots[ent.HotBarIndex].Item;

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

        if (hand.IsBuildable && mouse.IsSecondaryDown() && secondaryCooldown <= 0 && TargetTable() == null)
        {
            ent.Construction = new() { Action = ConstructionAction.Place };
            viewModelAnimation.Secondary();
            secondaryCooldown = 4;
        }
    }

    private Vec3i? TargetTable()
    {
        var target = selected.Select(ent.Position, ent.LookAt, 5);
        return target is { } hit && blocks.TryGet(hit.Loc, out var block) && block.IsCraftingTable ? hit.Loc : null;
    }

    public void Input()
    {
        if (!reject && mouse.IsSecondaryPressed() && TargetTable() is { } loc)
        {
            viewModelAnimation.Secondary();
            inventory.Submit(InventoryOperation.OpenTable(loc, ent.LookAt));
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
