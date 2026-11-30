namespace Craftdig;

[Player]
public class PlayerWorldRender(
    RootCanvas canvas,
    AppMenuVisibility visibility,
    DimensionContext dimension,
    DimensionSelected selected,
    DimensionFrontend dimensionFrontend,
    PlayerEnt player,
    PlayerRenderer playerRenderer,
    PlayerViewModelRenderer playerViewModelRenderer)
{
    public void Render(bool playing)
    {
        dimensionFrontend.Frame();
        dimension.Frame();
        playerRenderer.Render(canvas.Size, playing ? selected[player] : null);

        if (!visibility.Hidden)
            playerViewModelRenderer.Render(canvas.Size);
    }
}
