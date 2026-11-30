namespace Craftdig;

[Module]
public class ModuleMultiplayerLoginMenu(
    AppStyle s,
    ModuleMultiplayerCredentials multiplayerCredentials)
{
    public void Create(EntMut root, Action<EntMut> onAuthenticated)
    {
        Node(root, out var form)
            .Mutate(s.Form)
            .AlignmentV(Alignment.Center);
        {
            Node(form)
                .Mutate(s.Label)
                .AlignmentV(Alignment.Horizontal)
                .TextV("Google Login")
                .OnFrameF(() =>
                {
                    if (multiplayerCredentials.Email == null)
                        return;

                    PopMenu(root);
                    onAuthenticated(root);
                });

            Node(form)
                .Mutate(s.Button)
                .TextV("Login")
                .IsInputDisabledF(() => multiplayerCredentials.IsLoggingIn)
                .OnPressF(multiplayerCredentials.StartLogin);

            Node(form)
                .Mutate(s.Button)
                .TextV("Cancel")
                .OnPressF(() =>
                {
                    multiplayerCredentials.StopLogin();
                    PopMenu(root);
                });
        }
    }
}
