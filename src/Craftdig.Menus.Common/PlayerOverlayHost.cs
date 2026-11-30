namespace Craftdig;

[Player]
public class PlayerOverlayHost(
    AppMenuVisibility visibility,
    AppStyle s,
    DimensionSharedVertexBufferMenu svbMenu,
    PlayerOverlayMenu overlayMenu,
    PlayerDebugMenu debugMenu,
    PlayerCrosshairDraw crosshair)
{
    private readonly EntMut overlay = Node(visibility.Root)
        .InnerAlignmentSnapV(s.ItemSpacingXS)
        .Mutate(overlayMenu.Create);

    public EntMut Overlay => overlay;

    public void Load()
    {
        Node(overlay)
            .Mutate(debugMenu.Create);

        Node(overlay)
            .Mutate(svbMenu.Create);
    }

    public void Unload() => NodesRemove(visibility.Root, overlay);

    public void Draw() => crosshair.Draw();
}
