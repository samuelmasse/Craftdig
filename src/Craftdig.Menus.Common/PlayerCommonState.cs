namespace Craftdig;

[Player]
public class PlayerCommonState(
    AppMenuVisibility visibility,
    PlayerInputFocus inputFocus,
    PlayerOverlayHost overlay,
    PlayerMenuController menus,
    PlayerInventoryDropController drops,
    PlayerWorldRender worldRender) : State
{
    public EntMut Overlay => overlay.Overlay;
    public bool Paused => menus.Paused;
    public bool Playing => !visibility.Hidden && !menus.Paused && !menus.InventoryOpen;
    public bool CycleDimensionPressed => inputFocus.CycleDimensionPressed(Playing);
    public bool ShowNameplates => !visibility.Hidden && !menus.InventoryOpen;

    public override void Load()
    {
        menus.Load(click => drops.DropCursor(menus.InventoryOpen, click));
        overlay.Load();
    }

    public override void Unload()
    {
        drops.Clear();
        inputFocus.Release();
        menus.Unload();
        overlay.Unload();
    }

    public override void Update(double time)
    {
        if (!visibility.Hidden)
            menus.Update();

        drops.Update(visibility.Hidden, menus.Paused, menus.InventoryOpen);
        inputFocus.Update(Playing);
    }

    public override void Render() => worldRender.Render(Playing);

    public override void Draw() => overlay.Draw();
}
