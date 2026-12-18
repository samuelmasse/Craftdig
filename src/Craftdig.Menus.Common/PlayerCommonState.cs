namespace Craftdig;

[Player]
public class PlayerCommonState(
    AppControls controls,
    AppMenuVisibility visibility,
    PlayerInputFocus inputFocus,
    PlayerOverlayHost overlay,
    PlayerMenuController menus,
    PlayerInventoryDropController drops,
    PlayerWorldRender worldRender) : State
{
    private ContextLeases leases;

    public EntMut Overlay => overlay.Overlay;
    public bool Paused => menus.Paused;
    public bool Playing => !visibility.Hidden && !menus.Paused && !menus.InventoryOpen;
    public bool CycleDimensionPressed => inputFocus.CycleDimensionPressed(Playing);
    public bool ShowNameplates => !visibility.Hidden && !menus.InventoryOpen;

    public override void Load()
    {
        menus.Load(click => drops.DropCursor(menus.InventoryOpen, click));
        overlay.Load();
        SyncContexts();
    }

    public override void Unload()
    {
        leases.DisposeAll();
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
        SyncContexts();
    }

    public override void Render() => worldRender.Render(Playing);

    public override void Draw() => overlay.Draw();

    private void SyncContexts()
    {
        var active = !visibility.Hidden;
        SyncLease(ref leases.Player, controls.PlayerContext, active);
        SyncLease(ref leases.Gameplay, controls.GameplayContext, Playing);
        SyncLease(ref leases.Inventory, controls.InventoryContext, active && menus.InventoryOpen);
        SyncLease(ref leases.Debug, controls.DebugContext, active);
    }

    private static void SyncLease(ref InputContextLease lease, InputContext context, bool shouldBeActive)
    {
        if (shouldBeActive && !lease.IsActive)
            lease = context.Acquire();
        else if (!shouldBeActive && lease.IsActive)
            lease.Dispose();
    }

    private struct ContextLeases
    {
        public InputContextLease Player;
        public InputContextLease Gameplay;
        public InputContextLease Inventory;
        public InputContextLease Debug;

        public void DisposeAll()
        {
            Player.Dispose();
            Gameplay.Dispose();
            Inventory.Dispose();
            Debug.Dispose();
        }
    }
}
