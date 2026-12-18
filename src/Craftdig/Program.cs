var userPaths = new GameUserPaths("Craftdig");

RootLoop.Run<RootBootState>(
    new GlfwOpenGLHost(),
    [
        new UiSetup(),
        new EngineShortcutsSetup(),
        new WindowConfigSetup(userPaths.WindowConfigPath),
        new InputConfigSetup(userPaths.ControlsConfigPath),
    ],
    root =>
    {
        var screen = root.Get<RootScreen>();
        screen.Size = screen.MonitorSize / 4u * 3u;
    });
