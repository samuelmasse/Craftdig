namespace Craftdig;

[App]
public class AppOverlayMenus(
    AppTooltipMenu tooltipMenu,
    AppZoomMenu zoomMenu,
    AppFpsMenu fpsMenu)
{
    public void Attach(EntMut root)
    {
        Node(root)
            .OrderValueV(2)
            .Mutate(tooltipMenu.Create);
        Node(root)
            .OrderValueV(5)
            .Mutate(zoomMenu.Create);
        Node(root)
            .OrderValueV(5)
            .Mutate(fpsMenu.Create);
    }
}
