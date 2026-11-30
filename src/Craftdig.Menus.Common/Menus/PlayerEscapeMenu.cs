namespace Craftdig;

[Player]
public class PlayerEscapeMenu(AppStyle s, AppSettingsMenu settingsMenu, ModuleReturnToMenuAction returnToMenu)
{
    public void Create(EntMut root)
    {
        Node(root, out var list)
            .Mutate(s.VerticalList)
            .SizeV((s.ItemWidthL, 0))
            .InnerSpacingV(s.ItemSpacing)
            .PaddingV((s.ItemSpacing, s.ItemSpacing, s.ItemSpacing, s.ItemSpacing))
            .AlignmentV(Alignment.Center)
            .ColorV(s.BoardColor);
        {
            Node(list)
                .Mutate(s.LabelDark)
                .TextV("Game Menu")
                .AlignmentV(Alignment.Horizontal);

            Node(list)
                .Mutate(s.Button)
                .TextV("Back to Game")
                .OnPressF(() => PopMenu(root));

            Node(list)
                .Mutate(s.Button)
                .TextV("Settings")
                .OnPressF(() => PushMenu(root, settingsMenu.Create));

            Node(list)
                .Mutate(s.Button)
                .TextV("Quit")
                .OnPressF(returnToMenu.Run);
        }
    }
}
