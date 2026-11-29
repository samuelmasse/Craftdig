namespace Craftdig;

[Player]
public class PlayerConstruction(
    RootMouse mouse,
    PlayerEnt ent,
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

        if (reject)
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

        if (hand.IsBuildable && mouse.IsSecondaryDown() && secondaryCooldown <= 0)
        {
            ent.Construction = new() { Action = ConstructionAction.Place };
            viewModelAnimation.Secondary();
            secondaryCooldown = 4;
        }
    }

    public void Input()
    {
        if (!mouse.IsMainDown())
            mainCooldown = 0;

        if (!mouse.IsSecondaryDown())
            secondaryCooldown = 0;

        if (!mouse.IsMainDown() && !mouse.IsSecondaryDown())
            reject = false;
    }
}
