namespace Craftdig;

[Module]
public class ModuleSingleplayerDeleteWorldMenu(
    AppStyle s,
    ModuleSingleplayerDeleteWorldAction deleteWorldAction)
{
    public void Create(EntMut root, WorldEntry world)
    {
        Node(root, out var form)
            .Mutate(s.Dialog);
        {
            Node(form)
                .Mutate(s.Label)
                .AlignmentV(Alignment.Horizontal)
                .TextV("Are you sure you want to delete this world?");

            Node(form)
                .Mutate(s.Label)
                .AlignmentV(Alignment.Horizontal)
                .TextV($"'{world.Meta.Name}' will be lost forever! (A long time!)");

            Node(form, out var buttons)
                .Mutate(s.DialogButtons)
                .MarginV((0, s.ItemHeight, 0, 0));
            {
                Node(buttons)
                    .Mutate(s.Button)
                    .SizeRelativeV((0, 0))
                    .SizeV((s.ItemWidthL, s.ItemHeight))
                    .TextV("Delete")
                    .OnPressF(() =>
                    {
                        deleteWorldAction.Run(world);
                        PopMenu(root);
                        RefreshMenu(root);
                    });

                Node(buttons)
                    .Mutate(s.Button)
                    .SizeRelativeV((0, 0))
                    .SizeV((s.ItemWidthL, s.ItemHeight))
                    .TextV("Cancel")
                    .OnPressF(() => PopMenu(root));
            }
        }
    }
}
