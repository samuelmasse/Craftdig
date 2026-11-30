namespace Craftdig;

[Player]
public class PlayerInventoryMenus(
    PlayerCreativeInventoryMenu creative,
    PlayerSurvivalInventoryMenu survival)
{
    public Action<EntMut> Creative => creative.Create;
    public Action<EntMut> Survival => survival.Create;
}
