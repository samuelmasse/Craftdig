namespace Craftdig;

[App]
public class AppDevClientToggle(
    Log log,
    RootKeyboard keyboard,
    RootText text,
    AppClientOptions clientOptions)
{
    public bool Enabled => clientOptions.AllowNoAuth || clientOptions.AllowRawTcp;

    public ReadOnlySpan<char> StatusText() => text.Format(
        "F3: UseRawTcp = {0}, F4: NoAuthUser = {1}",
        clientOptions.UseRawTcp,
        clientOptions.NoAuthUser);

    public void Update()
    {
        if (clientOptions.AllowRawTcp && keyboard.IsKeyPressed(Keys.F3))
        {
            clientOptions.UseRawTcp = !clientOptions.UseRawTcp;
            log.Info("Development raw TCP mode changed to {0}", clientOptions.UseRawTcp);
        }

        if (clientOptions.AllowNoAuth && keyboard.IsKeyPressed(Keys.F4))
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
