namespace Craftdig;

[Module]
public class ModuleMenuState(
    RootBackbuffer backbuffer,
    RootScreen screen,
    RootUi ui,
    AppControls controls,
    AppMenuVisibility visibility,
    AppStyle s,
    ModuleMainBackgroundMenu mainBackgroundMenu,
    ModuleMainMenu mainMenu) : State
{
    private readonly EntMut menus = Node(visibility.Root)
        .InnerAlignmentSnapV(s.ItemSpacingXS);
    private BootState boot = new() { Watch = new() };
    private InputContextLease menuLease;

    public override void Load()
    {
        menuLease = controls.MenuContext.Acquire();
        menus.Mutate().StackRootV(menus);
        PushMenu(menus, mainMenu.Create, mainBackgroundMenu.Create);
        boot.Watch.Start();
    }

    public override void Unload()
    {
        menuLease.Dispose();
        NodesRemove(visibility.Root, menus);
    }

    public override void Update(double time)
    {
        if (!visibility.Hidden && !ui.Focus.IsEditingText && ui.Input.Cancel.WasPressed)
        {
            if (NodeStackCount(menus) > 1 && NodeStackTryPeek(menus, out var top) && !top.IsModalFV.Resolve())
                PopMenu(menus);
        }
    }

    public override void Frame(double time)
    {
        if (boot.Watch.ElapsedMilliseconds > 30)
            screen.IsVisible = true;

        if (!boot.Gc && boot.Frame >= 3 && boot.Watch.ElapsedMilliseconds > 15)
        {
            GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
            GC.WaitForPendingFinalizers();
            GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);

            boot.Gc = true;
        }

        boot.Frame++;
    }

    public override void Render() => backbuffer.Clear();

    private struct BootState
    {
        public Stopwatch Watch;
        public int Frame;
        public bool Gc;
    }
}
