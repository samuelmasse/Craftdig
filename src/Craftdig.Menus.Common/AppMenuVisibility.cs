namespace Craftdig;

[App]
public class AppMenuVisibility(RootUi ui, RootKeyboard keyboard, RootMouse mouse, RootScreen screen)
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

        if (!keyboard.IsKeyPressed(Keys.F1) && !(hidden && mouse.IsMainPressed()))
            return;

        if (!hidden)
        {
            ui.Mouse.Release();
            ui.Focus.Focus(default, false);
        }

        root.Mutate().IsDisabledV(!hidden);
    }
}
