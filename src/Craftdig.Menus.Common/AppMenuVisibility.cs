namespace Craftdig;

[App]
public class AppMenuVisibility(RootUi ui, RootMouse mouse, RootScreen screen, AppControls controls)
{
    private readonly EntMut root = Node(ui.Default.Root)
        .IsOrderedV(true);

    public EntMut Root => root;
    public bool Hidden => root.IsDisabledFV.Resolve();

    public void Update()
    {
        if (!screen.IsFocused)
            return;

        bool hidden = Hidden;

        if (!controls.ToggleHud.WasPressed && !(hidden && mouse.IsMainPressed()))
            return;

        if (!hidden)
        {
            ui.Mouse.Release();
            ui.Focus.Focus(default, false);
        }

        root.Mutate().IsDisabledV(!hidden);
    }
}
