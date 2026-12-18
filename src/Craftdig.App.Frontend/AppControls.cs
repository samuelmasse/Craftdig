namespace Craftdig;

/// <summary>Registers all Craftdig input contexts, keyboard/mouse bindings, and cached shortcut labels.</summary>
[App]
public class AppControls(RootInputActions actions, RootInputPrompts prompts)
{
    private const int HotBarStartIndex = 19;

    private readonly InputContext[] contexts = DefineContexts(actions);
    private readonly DigitalAction[] digitals = DefineDigitals(actions);
    private readonly AxisAction[] axes = DefineAxes(actions);
    private readonly Vector2Action[] vectors = DefineVectors(actions);
    private readonly Dictionary<(InputActionId, string), string> promptCache = [];
    private long cachedRevision = -1;

    /// <summary>Gets the underlying root input action registry.</summary>
    public RootInputActions Actions => actions;

    /// <summary>Gets the active 3D gameplay context.</summary>
    public InputContext GameplayContext => contexts[0];
    /// <summary>Gets the in-world player control context (pause, inventory, hotbar, drop).</summary>
    public InputContext PlayerContext => contexts[1];
    /// <summary>Gets the open inventory gesture context.</summary>
    public InputContext InventoryContext => contexts[2];
    /// <summary>Gets the in-world debug overlay context.</summary>
    public InputContext DebugContext => contexts[3];
    /// <summary>Gets the main menu context.</summary>
    public InputContext MenuContext => contexts[4];
    /// <summary>Gets the always-on global overlay context.</summary>
    public InputContext GlobalContext => contexts[5];

    /// <summary>Gets the jump and double-tap creative fly toggle action.</summary>
    public DigitalAction Jump => digitals[0];
    /// <summary>Gets the creative fly-up hold action.</summary>
    public DigitalAction FlyUp => digitals[1];
    /// <summary>Gets the crouch/sneak hold action.</summary>
    public DigitalAction Crouch => digitals[2];
    /// <summary>Gets the creative fly-down hold action.</summary>
    public DigitalAction FlyDown => digitals[3];
    /// <summary>Gets the sprint start/hold action.</summary>
    public DigitalAction Sprint => digitals[4];
    /// <summary>Gets the primary mine/break action.</summary>
    public DigitalAction PrimaryAction => digitals[5];
    /// <summary>Gets the secondary place/use/interact action.</summary>
    public DigitalAction SecondaryAction => digitals[6];
    /// <summary>Gets the hold-to-view multiplayer player list action.</summary>
    public DigitalAction PlayerList => digitals[7];
    /// <summary>Gets the creative random teleport action.</summary>
    public DigitalAction TeleportRandom => digitals[8];
    /// <summary>Gets the creative teleport history back action.</summary>
    public DigitalAction TeleportBack => digitals[9];
    /// <summary>Gets the creative teleport history forward action.</summary>
    public DigitalAction TeleportForward => digitals[10];
    /// <summary>Gets the creative cycle-dimension action.</summary>
    public DigitalAction CycleDimension => digitals[11];
    /// <summary>Gets the creative multiplayer step-tick action.</summary>
    public DigitalAction MultiplayerStepTick => digitals[12];
    /// <summary>Gets the creative multiplayer delay-tick action.</summary>
    public DigitalAction MultiplayerDelayTick => digitals[13];

    /// <summary>Gets the in-world pause/back action.</summary>
    public DigitalAction PauseMenu => digitals[14];
    /// <summary>Gets the survival inventory toggle action.</summary>
    public DigitalAction Inventory => digitals[15];
    /// <summary>Gets the creative inventory toggle action.</summary>
    public DigitalAction CreativeMenu => digitals[16];
    /// <summary>Gets the drop-one-item action.</summary>
    public DigitalAction DropItem => digitals[17];
    /// <summary>Gets the drop-full-stack action.</summary>
    public DigitalAction DropStack => digitals[18];

    /// <summary>Gets the inventory quick-move / quick-craft modifier hold action.</summary>
    public DigitalAction QuickMoveModifier => digitals[28];

    /// <summary>Gets the in-world debug overlay toggle action.</summary>
    public DigitalAction ToggleDebugInfo => digitals[29];
    /// <summary>Gets the multiplayer debug overlay toggle action.</summary>
    public DigitalAction ToggleMultiplayerDebug => digitals[30];
    /// <summary>Gets the creative multiplayer position-correction toggle action.</summary>
    public DigitalAction TogglePositionCorrection => digitals[31];
    /// <summary>Gets the shared vertex buffer debug overlay toggle action.</summary>
    public DigitalAction ToggleVertexBufferOverlay => digitals[32];

    /// <summary>Gets the main menu developer raw-TCP toggle action.</summary>
    public DigitalAction DevToggleRawTcp => digitals[33];
    /// <summary>Gets the main menu developer no-auth toggle action.</summary>
    public DigitalAction DevToggleNoAuth => digitals[34];

    /// <summary>Gets the global HUD/menu visibility toggle action.</summary>
    public DigitalAction ToggleHud => digitals[35];
    /// <summary>Gets the global FPS counter toggle action.</summary>
    public DigitalAction ToggleFps => digitals[36];

    /// <summary>Gets the hotbar previous/next cycle axis.</summary>
    public AxisAction HotBarCycle => axes[0];
    /// <summary>Gets the global UI zoom out/in axis.</summary>
    public AxisAction UiZoom => axes[1];

    /// <summary>Gets the 2D horizontal movement vector (WASD).</summary>
    public Vector2Action Move => vectors[0];
    /// <summary>Gets the 2D camera look delta vector (mouse delta).</summary>
    public Vector2Action Look => vectors[1];

    /// <summary>Returns the direct hotbar slot digital action for zero-based <paramref name="slotIndex"/> (0..8).</summary>
    public DigitalAction HotBarSlot(int slotIndex) => digitals[HotBarStartIndex + slotIndex];

    /// <summary>Formats the active key prompt for <paramref name="id"/> without per-frame allocations.</summary>
    public string FormatPrompt(InputActionId id, string fallback)
    {
        EnsureCacheCurrent();
        var key = (id, fallback);

        if (promptCache.TryGetValue(key, out var cached))
            return cached;

        var raw = prompts.FormatPrimary(id);
        var text = raw.Length > 0 ? raw : fallback;
        promptCache[key] = text;
        return text;
    }

    private void EnsureCacheCurrent()
    {
        var rev = actions.Revision;

        if (rev != cachedRevision)
        {
            cachedRevision = rev;
            promptCache.Clear();
        }
    }

    private static InputContext[] DefineContexts(RootInputActions actions) =>
    [
        actions.DefineContext("Gameplay", InputPriority.Gameplay, InputBlockPolicy.PassThrough, false),
        actions.DefineContext("Player", InputPriority.CommandBar, InputBlockPolicy.PassThrough, false),
        actions.DefineContext("Inventory", InputPriority.ActiveTool, InputBlockPolicy.PassThrough, false),
        actions.DefineContext("Debug", InputPriority.Debug, InputBlockPolicy.PassThrough, false),
        actions.DefineContext("Menu", InputPriority.PauseMenu, InputBlockPolicy.PassThrough, false),
        actions.DefineContext("Global", InputPriority.Modal - 10, InputBlockPolicy.PassThrough, true),
    ];

    private static DigitalAction[] DefineDigitals(RootInputActions actions)
    {
        var hold = InputActionOptions.DefaultHold;
        var exact = InputActionOptions.DefaultDigital;
        var jumpOptions = hold with { DoubleTapWindowSeconds = 0.25f };
        const int any = InputPlayerRouting.AnyPlayer;

        return
        [
            actions.DefineDigital("Gameplay", "Jump", "Jump / Double-Tap Fly", "Gameplay", any, jumpOptions,
                InputBinding.Key(Keys.Space)),
            actions.DefineDigital("Gameplay", "FlyUp", "Fly Up", "Gameplay", any, hold,
                InputBinding.Key(Keys.Space)),
            actions.DefineDigital("Gameplay", "Crouch", "Crouch / Sneak", "Gameplay", any, hold,
                InputBinding.Modifier(InputModifierMask.Shift)),
            actions.DefineDigital("Gameplay", "FlyDown", "Fly Down", "Gameplay", any, hold,
                InputBinding.Modifier(InputModifierMask.Shift)),
            actions.DefineDigital("Gameplay", "Sprint", "Sprint", "Gameplay", any, hold,
                InputBinding.Modifier(InputModifierMask.Control)),
            actions.DefineDigital("Gameplay", "PrimaryAction", "Mine / Break", "Gameplay", any, hold,
                InputBinding.Mouse(MouseButton.Left)),
            actions.DefineDigital("Gameplay", "SecondaryAction", "Place / Use", "Gameplay", any, hold,
                InputBinding.Mouse(MouseButton.Right)),
            actions.DefineDigital("Gameplay", "PlayerList", "Show Player List", "Gameplay", any, hold,
                InputBinding.Key(Keys.Tab)),
            actions.DefineDigital("Gameplay", "TeleportRandom", "Creative Random Teleport", "Gameplay", any, exact,
                InputBinding.Key(Keys.T)),
            actions.DefineDigital("Gameplay", "TeleportBack", "Creative Teleport Back", "Gameplay", any, exact,
                InputBinding.Key(Keys.R)),
            actions.DefineDigital("Gameplay", "TeleportForward", "Creative Teleport Forward", "Gameplay", any, exact,
                InputBinding.Key(Keys.Y)),
            actions.DefineDigital("Gameplay", "CycleDimension", "Creative Cycle Dimension", "Gameplay", any, exact,
                InputBinding.Key(Keys.F6)),
            actions.DefineDigital("Gameplay", "MultiplayerStepTick", "Creative Step Tick", "Gameplay", any, exact,
                InputBinding.Key(Keys.L)),
            actions.DefineDigital("Gameplay", "MultiplayerDelayTick", "Creative Delay Tick", "Gameplay", any, exact,
                InputBinding.Key(Keys.K)),

            actions.DefineDigital("Player", "PauseMenu", "Pause / Back", "Player", any, exact,
                InputBinding.Key(Keys.Escape)),
            actions.DefineDigital("Player", "Inventory", "Toggle Inventory", "Player", any, exact,
                InputBinding.Key(Keys.E)),
            actions.DefineDigital("Player", "CreativeMenu", "Toggle Creative Inventory", "Player", any, exact,
                InputBinding.Key(Keys.G)),
            actions.DefineDigital("Player", "DropItem", "Drop One Item", "Player", any, exact,
                InputBinding.Key(Keys.Q)),
            actions.DefineDigital("Player", "DropStack", "Drop Full Stack", "Player", any, exact,
                InputBinding.Key(Keys.Q, InputModifierMask.Control)),
            actions.DefineDigital("Player", "HotBar1", "Hotbar Slot 1", "Player", any, hold, InputBinding.Key(Keys.D1)),
            actions.DefineDigital("Player", "HotBar2", "Hotbar Slot 2", "Player", any, hold, InputBinding.Key(Keys.D2)),
            actions.DefineDigital("Player", "HotBar3", "Hotbar Slot 3", "Player", any, hold, InputBinding.Key(Keys.D3)),
            actions.DefineDigital("Player", "HotBar4", "Hotbar Slot 4", "Player", any, hold, InputBinding.Key(Keys.D4)),
            actions.DefineDigital("Player", "HotBar5", "Hotbar Slot 5", "Player", any, hold, InputBinding.Key(Keys.D5)),
            actions.DefineDigital("Player", "HotBar6", "Hotbar Slot 6", "Player", any, hold, InputBinding.Key(Keys.D6)),
            actions.DefineDigital("Player", "HotBar7", "Hotbar Slot 7", "Player", any, hold, InputBinding.Key(Keys.D7)),
            actions.DefineDigital("Player", "HotBar8", "Hotbar Slot 8", "Player", any, hold, InputBinding.Key(Keys.D8)),
            actions.DefineDigital("Player", "HotBar9", "Hotbar Slot 9", "Player", any, hold, InputBinding.Key(Keys.D9)),

            actions.DefineDigital("Inventory", "QuickMoveModifier", "Quick-Move / Craft Stack", "Inventory", any, hold,
                InputBinding.Modifier(InputModifierMask.Shift)),

            actions.DefineDigital("Debug", "ToggleDebugInfo", "Toggle Debug Overlay", "Debug", any, exact, InputBinding.Key(Keys.F3)),
            actions.DefineDigital("Debug", "ToggleMultiplayerDebug", "Toggle Multiplayer Debug", "Debug", any, exact,
                InputBinding.Key(Keys.F4)),
            actions.DefineDigital("Debug", "TogglePositionCorrection", "Creative Toggle Position Correction", "Debug", any, exact,
                InputBinding.Key(Keys.F2)),
            actions.DefineDigital("Debug", "ToggleVertexBufferOverlay", "Toggle Vertex Buffer Overlay", "Debug", any, exact,
                InputBinding.Key(Keys.F7)),

            actions.DefineDigital("Menu", "DevToggleRawTcp", "Dev Toggle Raw TCP", "Menu", any, exact, InputBinding.Key(Keys.F3)),
            actions.DefineDigital("Menu", "DevToggleNoAuth", "Dev Toggle No-Auth", "Menu", any, exact, InputBinding.Key(Keys.F4)),

            actions.DefineDigital("Global", "ToggleHud", "Toggle HUD / Menus", "Global", any, exact, InputBinding.Key(Keys.F1)),
            actions.DefineDigital("Global", "ToggleFps", "Toggle FPS Counter", "Global", any, exact, InputBinding.Key(Keys.F9)),
        ];
    }

    private static AxisAction[] DefineAxes(RootInputActions actions) =>
    [
        actions.DefineAxis("Gameplay", "HotBarCycle", "Cycle Hotbar Slot",
            InputBinding.Axis(InputBinding.WheelUp().Primary, InputBinding.WheelDown().Primary))
            .WithLabels("previous", "next"),
        actions.DefineAxis("Global", "UiZoom", "Adjust UI Scale", "Global", InputPlayerRouting.AnyPlayer, InputActionOptions.DefaultDigital,
            InputBinding.Axis(InputStep.Key(Keys.Minus, InputModifierMask.Control), InputStep.Key(Keys.Equal, InputModifierMask.Control)),
            InputBinding.Axis(
                InputStep.Key(Keys.KeypadSubtract, InputModifierMask.Control),
                InputStep.Key(Keys.KeypadAdd, InputModifierMask.Control)))
            .WithLabels("zoom out", "zoom in"),
    ];

    private static Vector2Action[] DefineVectors(RootInputActions actions) =>
    [
        actions.DefineVector2("Gameplay", "Move", "Move", "Gameplay", InputPlayerRouting.AnyPlayer, InputActionOptions.DefaultMove,
            InputBinding.Wasd()),
        actions.DefineVector2("Gameplay", "Look", "Look / Aim", "Gameplay", InputPlayerRouting.AnyPlayer, InputActionOptions.DefaultLook,
            InputBinding.MouseDelta()),
    ];
}
