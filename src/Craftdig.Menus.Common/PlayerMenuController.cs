namespace Craftdig;

[Player]
public class PlayerMenuController(
    RootUi ui,
    AppControls controls,
    AppMenuVisibility visibility,
    AppStyle s,
    PlayerEnt player,
    IPlayerInventoryActions inventoryActions,
    PlayerEscapeMenu escapeMenu,
    PlayerHandMenu handMenu,
    PlayerInventoryMenus inventoryMenus)
{
    private readonly MenuNodes nodes = new()
    {
        Menus = Node(visibility.Root)
            .OrderValueV(1)
            .InnerAlignmentSnapV(s.ItemSpacingXS),
        Hand = Node(visibility.Root)
            .OrderValueV(1.5f)
            .InnerAlignmentSnapV(s.ItemSpacingXS)
            .IsDisabledV(true)
            .Mutate(handMenu.Create),
        Dark = Node(visibility.Root)
            .ColorV((0.3f, 0.3f, 0.3f, 0.3f))
            .IsDisabledV(true),
    };
    private MenuState state;

    public bool Paused => state.Paused;
    public bool InventoryOpen => state.Inv;

    public void Load(Action<InventoryClick> dropCursor)
    {
        nodes.Menus.Mutate().StackRootV(nodes.Menus);
        nodes.Dark.Mutate()
            .IsSelectableF(() => state.Inv)
            .OnPressF(() => dropCursor(InventoryClick.DropStack))
            .OnSecondaryPressF(() => dropCursor(InventoryClick.DropOne));
    }

    public void Unload()
    {
        NodesRemove(visibility.Root, nodes.Hand);
        NodesRemove(visibility.Root, nodes.Menus);
        NodesRemove(visibility.Root, nodes.Dark);
    }

    public void Update()
    {
        if (state.OpenSlots != 0 && state.OpenSlots != player.OpenSlotCount)
        {
            PopMenu(nodes.Menus);
            state.OpenSlots = 0;
            state.Inv = false;
        }

        HandleMenuKeys();

        if (NodeStackCount(nodes.Menus) == 0 && player.OpenSlotCount != 0)
        {
            state.OpenSlots = player.OpenSlotCount;
            OpenInventory(inventoryMenus.Survival);
        }

        SyncBackdrop();
    }

    private void HandleMenuKeys()
    {
        if (ui.Focus.IsEditingText)
            return;

        var menuOpen = NodeStackCount(nodes.Menus) > 0;

        if (controls.PauseMenu.WasPressed || (menuOpen && ui.Input.Cancel.WasPressed))
        {
            HandleEscape();
            return;
        }

        if (controls.Inventory.WasPressed)
        {
            if (state.OpenSlots != 0)
            {
                inventoryActions.Submit(InventoryOperation.CloseContainer());
                PopMenu(nodes.Menus);
            }
            else if (!menuOpen)
                inventoryActions.Submit(InventoryOperation.OpenInventory());

            return;
        }

        if (!controls.CreativeMenu.WasPressed || !player.IsCreativePlayer)
            return;

        if (!menuOpen && player.OpenSlotCount == 0)
            OpenInventory(inventoryMenus.Creative);
        else if (state.Inv && state.OpenSlots == 0)
        {
            inventoryActions.Submit(InventoryOperation.CloseContainer());
            PopMenu(nodes.Menus);
        }
    }

    private void HandleEscape()
    {
        if (NodeStackCount(nodes.Menus) > 0)
        {
            if (state.Inv)
                inventoryActions.Submit(InventoryOperation.CloseContainer());

            PopMenu(nodes.Menus);
            return;
        }

        state.Paused = true;
        PushMenu(nodes.Menus, escapeMenu.Create);
    }

    private void SyncBackdrop()
    {
        int count = NodeStackCount(nodes.Menus);

        if (count > 0 && nodes.Dark.IsDisabledFV.Resolve())
            nodes.Dark.Mutate().IsDisabledV(false);

        if (count == 0 && !nodes.Dark.IsDisabledFV.Resolve())
        {
            state.Paused = false;
            state.Inv = false;
            nodes.Hand.Mutate().IsDisabledV(true);
            state.OpenSlots = 0;
            nodes.Dark.Mutate().IsDisabledV(true);
        }
    }

    private void OpenInventory(Action<EntMut> create)
    {
        state.Inv = true;
        nodes.Hand.Mutate().IsDisabledV(false);
        PushMenu(nodes.Menus, create);
    }

    private struct MenuNodes
    {
        public EntMut Menus;
        public EntMut Hand;
        public EntMut Dark;
    }

    private struct MenuState
    {
        public int OpenSlots;
        public bool Paused;
        public bool Inv;
    }
}
