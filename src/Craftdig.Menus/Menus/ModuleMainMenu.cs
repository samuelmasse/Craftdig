namespace Craftdig;

[Module]
public class ModuleMainMenu(
    RootScreen screen,
    AppStyle s,
    AppSettingsMenu settingsMenu,
    AppDevClientToggle devToggle,
    ModuleSingleplayerWorldSelectMenu worldSelectMenu,
    ModuleMultiplayerFlow multiplayerFlow)
{
    public void Create(EntMut root)
    {
        Node(root, out var list)
            .Mutate(s.VerticalList)
            .AlignmentV(Alignment.Center)
            .InnerSpacingV(s.ItemSpacingXXL)
            .SizeInnerMaxRelativeV(s.Horizontal);
        {
            Node(list)
                .Mutate(s.Label)
                .TextV("Craftdig")
                .FontSizeV(s.FontSizeTitle)
                .FontPaddingV((s.ItemSpacing, 0, s.ItemSpacing, 0))
                .AlignmentV(Alignment.Horizontal);

            Node(list, out var list2)
                .Mutate(s.VerticalList)
                .AlignmentV(Alignment.Horizontal)
                .InnerSpacingV(s.ItemSpacing)
                .SizeV((s.ItemWidthL, 0));
            {
                Node(list2)
                    .Mutate(s.Button)
                    .OnPressF(() => PushMenu(root, worldSelectMenu.Create, s.Darken))
                    .TextV("Singleplayer");

                Node(list2)
                    .Mutate(s.Button)
                    .TextV("Multiplayer")
                    .OnPressF(() => multiplayerFlow.Open(root));

                Node(list2)
                    .Mutate(s.Button)
                    .OnPressF(() => PushMenu(root, settingsMenu.Create, s.Darken))
                    .TextV("Settings");

                Node(list2)
                    .Mutate(s.Button)
                    .OnPressF(screen.Close)
                    .TextV("Quit");
            }
        }

        Node(root)
            .Mutate(s.Label)
            .TextV("Craftdig 0.1")
            .AlignmentV(Alignment.Left | Alignment.Bottom)
            .OffsetV((s.ItemSpacingS, -s.ItemSpacingXS));

        if (devToggle.Enabled)
        {
            Node(root)
                .Mutate(s.Label)
                .TextF(devToggle.StatusText)
                .AlignmentV(Alignment.Right | Alignment.Bottom)
                .OffsetV((-s.ItemSpacingS, -s.ItemSpacingXS))
                .OnUpdateF(devToggle.Update);
        }
    }
}
