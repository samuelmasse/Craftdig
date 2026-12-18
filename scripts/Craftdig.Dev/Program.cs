var bridge = new BridgeSetup()
    .WithHost((root, host) =>
    {
        var lookup = new CraftdigBridgeLookup(root.Get<InjectorScopeGraph>());
        host.AddDescriber(new CraftdigBridgeDescriber(lookup));
        host.AddSpatialView(new CraftdigBridgeSpatialView(lookup, root.Get<RootCanvas>()));
        host.AddMutationHook(new CraftdigBridgeMutationHook(lookup));
        host.AddSectionProvider(new CraftdigBridgeSections(
            new CraftdigBridgeCatalogSections(lookup),
            new CraftdigBridgePlaySections(lookup),
            lookup));
        host.SetClockControl(new CraftdigBridgeClock(lookup));
        host.AddActionProvider(new CraftdigBridgeActions(
            lookup,
            new CraftdigBridgePlayerActions(lookup),
            new CraftdigBridgeBlockActions(lookup)));
        host.AddPerfProvider(new CraftdigBridgePerfProvider(lookup));
    });

RootLoop.Run<RootLoadNativeState>(
    new GlfwOpenGLHost(),
    [new UiSetup(), new EngineShortcutsSetup(), bridge],
    root =>
    {
        root.Add(new RootFailSafeConfig { Enabled = false });
        var screen = root.Get<RootScreen>();
        screen.Size = screen.MonitorSize / 4u * 3u;
    });
