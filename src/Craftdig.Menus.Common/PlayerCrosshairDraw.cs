namespace Craftdig;

[Player]
public class PlayerCrosshairDraw(
    RootCanvas canvas,
    RootUi ui,
    RootSprites sprites,
    AppMenuVisibility visibility)
{
    public void Draw()
    {
        if (visibility.Hidden)
            return;

        float cht = 4 * ui.Scale.Scale;
        float chl = cht * 9;
        var c = (Vec2)canvas.Size / 2;

        sprites.Batch.Draw(c - (cht / 2, chl / 2), (cht, chl));
        sprites.Batch.Draw(c - (chl / 2, cht / 2), (chl, cht));
    }
}
