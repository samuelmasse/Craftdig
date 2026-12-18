namespace Craftdig;

[App]
public class AppDevClientToggle(
    Log log,
    RootText text,
    AppControls controls,
    AppClientOptions clientOptions)
{
    public bool Enabled => clientOptions.AllowNoAuth || clientOptions.AllowRawTcp;

    public ReadOnlySpan<char> StatusText() => text.Format(
        "{0}: UseRawTcp = {1}, {2}: NoAuthUser = {3}",
        controls.FormatPrompt(controls.DevToggleRawTcp.Id, "F3"),
        clientOptions.UseRawTcp,
        controls.FormatPrompt(controls.DevToggleNoAuth.Id, "F4"),
        clientOptions.NoAuthUser);

    public void Update()
    {
        if (clientOptions.AllowRawTcp && controls.DevToggleRawTcp.WasPressed)
        {
            clientOptions.UseRawTcp = !clientOptions.UseRawTcp;
            log.Info("Development raw TCP mode changed to {0}", clientOptions.UseRawTcp);
        }

        if (clientOptions.AllowNoAuth && controls.DevToggleNoAuth.WasPressed)
        {
            if (clientOptions.NoAuthUser == null)
                clientOptions.NoAuthUser = clientOptions.DefaultNoAuthUser;
            else clientOptions.NoAuthUser = null;

            log.Info(
                "Development no-auth mode changed to {0}",
                clientOptions.NoAuthUser != null);
        }
    }
}
