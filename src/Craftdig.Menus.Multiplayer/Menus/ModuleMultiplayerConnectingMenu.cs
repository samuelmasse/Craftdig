namespace Craftdig;

[Module]
public class ModuleMultiplayerConnectingMenu(
    AppStyle s,
    ModuleMultiplayerConnectAction multiplayerConnectAction,
    ModuleMultiplayerJoinAction multiplayerJoinAction)
{
    public void Create(EntMut root)
    {
        Node(root, out var form)
            .Mutate(s.Form)
            .AlignmentV(Alignment.Center);
        {
            Node(form)
                .Mutate(s.Label)
                .AlignmentV(Alignment.Horizontal)
                .TextF(() => multiplayerConnectAction.Exception != null
                    ? multiplayerConnectAction.Exception.Message
                    : "Connecting...")
                .OnFrameF(() =>
                {
                    if (multiplayerConnectAction.Connecting)
                        return;

                    if (multiplayerConnectAction.TryTakeConnection(
                            out var socket,
                            out var identitySession))
                        multiplayerJoinAction.Run(socket, identitySession);
                });

            Node(form)
                .Mutate(s.Button)
                .TextV("Cancel")
                .OnPressF(() =>
                {
                    multiplayerConnectAction.Cancel();
                    PopMenu(root);
                });
        }
    }
}
