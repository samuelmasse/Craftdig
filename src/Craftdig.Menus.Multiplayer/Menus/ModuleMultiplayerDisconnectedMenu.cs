namespace Craftdig;

[Module]
public class ModuleMultiplayerDisconnectedMenu(
    AppStyle s,
    ModuleReturnToMenuAction returnToMenu)
{
    public void Create(EntMut root)
    {
        Node(root, out var form)
            .Mutate(s.VerticalList)
            .SizeV((s.ItemWidth * 2, 0))
            .InnerSpacingV(s.ItemSpacing)
            .AlignmentV(Alignment.Center);
        {
            Node(form)
                .Mutate(s.Label)
                .AlignmentV(Alignment.Horizontal)
                .TextV("Connection lost");

            Node(form)
                .Mutate(s.Button)
                .TextV("Ok")
                .OnPressF(returnToMenu.Run);
        }
    }
}
