namespace Craftdig;

[Module]
public class ModuleMultiplayerFlow(
    AppStyle s,
    AppClientOptions clientOptions,
    ModuleMultiplayerCredentials credentials,
    ModuleMultiplayerLoginMenu loginMenu,
    ModuleMultiplayerServerBrowserMenu serverBrowserMenu)
{
    public void Open(EntMut root)
    {
        if (clientOptions.NoAuthUser != null || credentials.Email != null)
        {
            OpenBrowser(root);
            return;
        }

        if (!credentials.NeedLogin && !credentials.IsLoggingIn)
            credentials.StartLogin();

        OpenLogin(root);
    }

    private void OpenBrowser(EntMut root) =>
        PushMenu(root, r => serverBrowserMenu.Create(r, OpenLogin), s.Darken);

    private void OpenLogin(EntMut root) =>
        PushMenu(root, r => loginMenu.Create(r, OpenBrowser), s.Darken);
}
