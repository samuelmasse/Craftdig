namespace Craftdig;

[Module]
public class ModuleSingleplayerEditWorldMenu(
    AppStyle s,
    AppTextbox textbox,
    ModuleSingleplayerRenameWorldAction renameWorldAction)
{
    public void Create(EntMut root, WorldEntry world)
    {
        var name = new StringBuilder(world.Meta.Name);

        Node(root, out var form)
            .Mutate(s.Form)
            .OffsetV((0, s.ItemHeight));
        {
            Node(form)
                .Mutate(s.Label)
                .TextV("World Name");

            Node(form)
                .Mutate(textbox.Apply)
                .TextboxMaxLengthV(29)
                .TextboxStringBuilderV(name)
                .IsInitialFocusV(true);
        }

        Node(root, out var bottomBar)
            .Mutate(s.BottomBar)
            .SizeV((0, s.BarHeight - s.ItemHeight));
        {
            Node(bottomBar, out var buttonsList)
                .Mutate(s.ButtonBar);
            {
                Node(buttonsList)
                    .Mutate(s.Button)
                    .SizeV((s.ItemWidthL, s.ItemHeight))
                    .TextV("Save")
                    .OnPressF(() =>
                    {
                        renameWorldAction.Run(world, name.ToString());
                        PopMenu(root);
                        RefreshMenu(root);
                    });

                Node(buttonsList)
                    .Mutate(s.Button)
                    .SizeV((s.ItemWidthL, s.ItemHeight))
                    .TextV("Cancel")
                    .OnPressF(() => PopMenu(root));
            }
        }
    }
}
