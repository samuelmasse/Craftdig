namespace Craftdig;

[App]
public class AppScript(AppMenuVisibility menus) : Script
{
    // Let UI dispatch the restore press while its controls are still hidden.
    public override float Order => 1;

    public override void Update(double time) => menus.Update();
}
