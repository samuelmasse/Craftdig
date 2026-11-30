namespace Craftdig;

[Player]
public class PlayerCommonState(
    RootCanvas canvas,
    RootInput input,
    RootUi ui,
    AppMenuVisibility visibility,
    RootKeyboard keyboard,
    AppDevTravel devTravel,
    PlayerEnt player,
    PlayerControls controls,
    IPlayerInventoryActions inventoryActions,
    PlayerInventoryGestures gestures,
    RootSprites sprites,
    DimensionContext dimension,
    DimensionSelected selected,
    DimensionFrontend dimensionFrontend,
    DimensionSharedVertexBufferMenu dimensionSharedVertexBufferMenu,
    PlayerRenderer playerRenderer,
    PlayerViewModelRenderer playerViewModelRenderer,
    PlayerConstruction construction,
    PlayerDebugMenu debugMenu,
    PlayerEscapeMenu escapeMenu,
    PlayerOverlayMenu playerOverlayMenu,
    PlayerHandMenu playerHandMenu,
    PlayerCreativeInventoryMenu creativeInventoryMenu,
    PlayerSurvivalInventoryMenu survivalInventoryMenu,
    AppStyle s) : State
{
    private readonly EntMut menus = Node(visibility.Root)
        .OrderValueV(1)
        .InnerAlignmentSnapV(s.ItemSpacingXS);
    private readonly EntMut overlay = Node(visibility.Root)
        .InnerAlignmentSnapV(s.ItemSpacingXS)
        .Mutate(playerOverlayMenu.Create);
    private readonly EntMut hand = Node(visibility.Root)
        .OrderValueV(1.5f)
        .InnerAlignmentSnapV(s.ItemSpacingXS)
        .IsDisabledV(true)
        .Mutate(playerHandMenu.Create);
    private readonly EntMut dark = Node(visibility.Root)
        .ColorV((0.3f, 0.3f, 0.3f, 0.3f))
        .IsDisabledV(true);

    private int openSlots;
    private bool paused;
    private bool inv;

    public EntMut Overlay => overlay;
    public bool Paused => paused;
    public bool Playing => !visibility.Hidden && !paused && !inv;
    public bool CycleDimensionPressed => Playing && devTravel.Enabled && player.IsCreativePlayer && keyboard.IsKeyPressed(Keys.F6);
    public bool ShowNameplates => !visibility.Hidden && !inv;

    public override void Load()
    {
        menus.Mutate().StackRootV(menus);
        dark.Mutate()
            .IsSelectableF(() => inv)
            .OnPressF(() => DropCursor(InventoryClick.DropStack))
            .OnSecondaryPressF(() => DropCursor(InventoryClick.DropOne));
        Node(overlay).Mutate(debugMenu.Create);
        Node(overlay).Mutate(dimensionSharedVertexBufferMenu.Create);
    }

    public override void Unload()
    {
        gestures.Clear();
        SetMouseTracking(false);
        NodesRemove(visibility.Root, hand);
        NodesRemove(visibility.Root, menus);
        NodesRemove(visibility.Root, overlay);
        NodesRemove(visibility.Root, dark);
    }

    public override void Update(double time)
    {
        if (!visibility.Hidden)
        {
            UpdateMenus();

            if (inv)
                gestures.Update();

            if (!paused && controls.DropItem.Run())
                DropItem();
        }

        if (!inv || visibility.Hidden)
            gestures.Cancel();

        SetMouseTracking(Playing);
        if (Playing)
            ui.Focus.Focus(default, false);
        else construction.Reject();
    }

    private void DropCursor(InventoryClick click)
    {
        if (!inv || player.Offhand == default)
            return;

        gestures.Cancel();
        inventoryActions.Submit(InventoryOperation.DropCursor(click));
    }

    private void DropItem()
    {
        var control = keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl);
        var click = control ? InventoryClick.DropStack : InventoryClick.DropOne;

        if (!inv)
        {
            inventoryActions.Submit(InventoryOperation.ClickSlot(InventoryContainer.HotBar, player.HotBarIndex, click));
            return;
        }

        var slot = ui.Mouse.Hovered.SlotFV.Resolve();

        if (slot != default)
            slot.InventoryClickFV.Resolve()?.Invoke(click);
    }

    private void SetMouseTracking(bool tracking)
    {
        input.Track = tracking;
        var mode = tracking ? CursorMode.Disabled : CursorMode.Normal;
        if (input.CursorMode != mode)
            input.CursorMode = mode;
    }

    private void UpdateMenus()
    {
        if (openSlots != 0 && openSlots != player.OpenSlotCount)
        {
            PopMenu(menus);
            openSlots = 0;
            inv = false;
        }

        if (keyboard.IsKeyPressed(Keys.Escape))
        {
            if (NodeStackCount(menus) > 0)
            {
                if (inv)
                    inventoryActions.Submit(InventoryOperation.CloseContainer());

                PopMenu(menus);
            }
            else
            {
                paused = true;
                PushMenu(menus, escapeMenu.Create);
            }
        }
        else if (keyboard.IsKeyPressed(Keys.E))
        {
            if (openSlots != 0)
            {
                inventoryActions.Submit(InventoryOperation.CloseContainer());
                PopMenu(menus);
            }
            else if (NodeStackCount(menus) == 0)
                inventoryActions.Submit(InventoryOperation.OpenInventory());
        }
        else if (keyboard.IsKeyPressed(Keys.G) && player.IsCreativePlayer)
        {
            if (NodeStackCount(menus) == 0 && player.OpenSlotCount == 0)
                OpenInventory(creativeInventoryMenu.Create);
            else if (inv && openSlots == 0)
            {
                inventoryActions.Submit(InventoryOperation.CloseContainer());
                PopMenu(menus);
            }
        }

        if (NodeStackCount(menus) == 0 && player.OpenSlotCount != 0)
        {
            openSlots = player.OpenSlotCount;
            OpenInventory(survivalInventoryMenu.Create);
        }

        if (NodeStackCount(menus) > 0 && dark.IsDisabledFV.Resolve())
            dark.Mutate().IsDisabledV(false);

        if (NodeStackCount(menus) == 0 && !dark.IsDisabledFV.Resolve())
        {
            paused = false;
            inv = false;
            hand.Mutate().IsDisabledV(true);
            openSlots = 0;
            dark.Mutate().IsDisabledV(true);
        }
    }

    private void OpenInventory(Action<EntMut> create)
    {
        inv = true;
        hand.Mutate().IsDisabledV(false);
        PushMenu(menus, create);
    }

    public override void Render()
    {
        dimensionFrontend.Frame();
        dimension.Frame();
        playerRenderer.Render(canvas.Size, Playing ? selected[player] : null);
        if (!visibility.Hidden)
            playerViewModelRenderer.Render(canvas.Size);
    }

    public override void Draw()
    {
        if (visibility.Hidden)
            return;

        float cht = 4 * ui.Scale.Scale;
        float chl = cht * 9;
        var c = (Vec2)canvas.Size / 2;

        sprites.Batch.Draw(c - (cht / 2, chl / 2), (cht, chl));
        sprites.Batch.Draw(c - (chl / 2, cht / 2), (chl, cht));
    }
}
