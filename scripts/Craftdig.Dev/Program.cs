RootLoop.Run<RootLoadNativeState>(new GlfwOpenGLHost(), [new UiSetup()], root => root.Add(new RootFailSafeConfig { Enabled = false }));
