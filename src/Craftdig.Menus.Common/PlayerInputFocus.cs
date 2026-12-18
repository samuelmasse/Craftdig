namespace Craftdig;

[Player]
public class PlayerInputFocus(
    RootInput input,
    RootUi ui,
    AppControls controls,
    AppDevTravel devTravel,
    PlayerEnt player,
    PlayerConstruction construction)
{
    public bool CycleDimensionPressed(bool playing) =>
        playing && devTravel.Enabled && player.IsCreativePlayer && controls.CycleDimension.WasPressed;

    public void Update(bool playing)
    {
        SetMouseTracking(playing);

        if (playing)
            ui.Focus.Focus(default, false);
        else construction.Reject();
    }

    public void Release() => SetMouseTracking(false);

    private void SetMouseTracking(bool tracking)
    {
        input.Track = tracking;
        var mode = tracking ? CursorMode.Disabled : CursorMode.Normal;

        if (input.CursorMode != mode)
            input.CursorMode = mode;
    }
}
