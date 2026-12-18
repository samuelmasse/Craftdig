namespace Craftdig;

[Player]
public class PlayerConstruction(
    AppControls controls,
    DimensionBlocks blocks,
    DimensionSelected selected,
    PlayerEnt ent,
    IPlayerInventoryActions inventory,
    PlayerViewModelAnimation viewModelAnimation)
{
    private CooldownState state = new() { Reject = true };

    public void Reject() => state.Reject = true;

    public void Tick()
    {
        if (state.MainCooldown > 0)
            state.MainCooldown--;

        if (state.SecondaryCooldown > 0)
            state.SecondaryCooldown--;

        if (state.Reject || ent.OpenSlotCount != 0)
            return;

        var hand = Slots.Read(ent.HotBarSlots, ent.HotBarIndex).Item;

        if (controls.PrimaryAction.IsDown)
        {
            if (!ent.IsCreativePlayer || state.MainCooldown == 0)
                ent.Construction = new() { Action = ConstructionAction.Remove };

            if (state.MainCooldown == 0)
            {
                viewModelAnimation.Primary();
                state.MainCooldown = 5;
            }
        }

        if ((hand.IsBuildable || hand.ToolKind == ToolKind.Hoe) &&
            controls.SecondaryAction.IsDown &&
            state.SecondaryCooldown <= 0 &&
            TargetMenu() == null)
        {
            ent.Construction = new() { Action = ConstructionAction.Use };
            viewModelAnimation.Secondary();
            state.SecondaryCooldown = 4;
        }
    }

    public void Input()
    {
        if (!state.Reject && controls.SecondaryAction.WasPressed && TargetMenu() is { } operation)
        {
            viewModelAnimation.Secondary();
            inventory.Submit(operation);
            Reject();
        }

        if (!controls.PrimaryAction.IsDown)
            state.MainCooldown = 0;

        if (!controls.SecondaryAction.IsDown)
            state.SecondaryCooldown = 0;

        if (!controls.PrimaryAction.IsDown && !controls.SecondaryAction.IsDown)
            state.Reject = false;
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

    private struct CooldownState
    {
        public bool Reject;
        public int MainCooldown;
        public int SecondaryCooldown;
    }
}
