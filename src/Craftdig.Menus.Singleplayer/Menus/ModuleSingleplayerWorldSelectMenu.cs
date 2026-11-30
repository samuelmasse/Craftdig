namespace Craftdig;

[Module]
public class ModuleSingleplayerWorldSelectMenu(
    AppStyle s,
    AppTextbox textbox,
    AppSelector selector,
    ModuleWorldScreenshots screenshots,
    ModuleSingleplayerPrepareWorldAction singleplayerPrepareWorldAction,
    ModuleSingleplayerListWorldsAction listWorldsAction,
    ModuleSingleplayerWorldMenus menus)
{
    public void Create(EntMut root)
    {
        var worlds = listWorldsAction.Run();
        bool[] filtered = new bool[worlds.Count];
        WorldEntry? selected = null;

        void Load(WorldPaths paths) => singleplayerPrepareWorldAction.Run(paths);

        Node(root, out var topBar)
            .Mutate(s.TopBar);
        {
            Node(topBar, out var topBarHor)
                .Mutate(s.VerticalList)
                .InnerSpacingV(s.ItemSpacing)
                .SizeInnerMaxRelativeV((1, 0))
                .AlignmentV(Alignment.Center);
            {
                Node(topBarHor)
                    .Mutate(s.Label)
                    .AlignmentV(Alignment.Horizontal)
                    .TextV("Select World");

                var search = new StringBuilder(string.Empty);

                Node(topBarHor)
                    .Mutate(textbox.Apply)
                    .TextboxMaxLengthV(29)
                    .SizeV((716, s.ItemHeight))
                    .TextboxStringBuilderV(search)
                    .IsInitialFocusV(true)
                    .TextboxOnTextUpdatedF(() =>
                    {
                        if (search.Length == 0)
                        {
                            filtered.AsSpan().Clear();
                            return;
                        }

                        var term = search.ToString();

                        for (int i = 0; i < worlds.Count; i++)
                            filtered[i] = !worlds[i].Meta.Name.Contains(term, StringComparison.InvariantCultureIgnoreCase);
                    });
            }
        }

        Node(root, out var middle)
            .Mutate(s.MiddleBar);
        {
            screenshots.Clear();
            selector.Create(middle, out var select);
            select.Mutate().OnFrameF(() => screenshots.RefillBucket());

            for (int i = 0; i < worlds.Count; i++)
            {
                var world = worlds[i];
                var itemHeight = 128;
                int index = i;

                Node(select, out var item)
                    .Mutate(s.SelectorItem)
                    .SizeRelativeV((0, 0))
                    .SizeV((s.ItemWidthL * 2f, itemHeight + s.ItemSpacingS * 2))
                    .OnFocusF(() => selected = world)
                    .OnUnselectF(() => selected = null)
                    .OnDoubleClickF(() => Load(world.Paths))
                    .FocusGroupV(select)
                    .IsDisabledF(() => filtered[index]);
                {
                    Node(item, out var itemContainer)
                        .SizeRelativeV((1, 1))
                        .PaddingV((s.ItemSpacingS, s.ItemSpacingS, s.ItemSpacingS, s.ItemSpacingS));
                    {
                        Node(itemContainer, out var itemIcon)
                            .Mutate(s.PointingCursor)
                            .IsSelectableV(true)
                            .SizeRelativeV((0, 0))
                            .SizeV((itemHeight, itemHeight))
                            .ColorV((0.2f, 0, 0.6f, 1))
                            .TextureF(() => screenshots[world.Dir])
                            .OnPressF(() => Load(world.Paths));
                        {
                            Node(itemIcon)
                                .ColorV((1, 1, 1, 0.5f))
                                .IsDisabledF(() => !itemIcon.IsHoveredR && !item.IsHoveredR);
                        }

                        Node(itemContainer, out var itemList)
                            .Mutate(s.VerticalList)
                            .SizeRelativeV((1, 0))
                            .OffsetV((itemHeight + s.ItemSpacingS, 0))
                            .SizeV((-itemHeight - s.ItemSpacingS, 0))
                            .AlignmentV(Alignment.Left | Alignment.Vertical);
                        {
                            Node(itemList)
                                .Mutate(s.Label)
                                .SizeV((0, s.ItemSpacingS))
                                .TextV(world.Meta.Name);

                            Node(itemList)
                                .Mutate(s.Label)
                                .TextColorV(s.TextColorFaint)
                                .TextV($"{Path.GetFileName(world.Dir)!} ({world.State.LastPlayed.ToLocalTime():yyyy-MM-dd HH 'h' mm})");

                            Node(itemList)
                                .Mutate(s.Label)
                                .TextColorV(s.TextColorFaint)
                                .TextV(world.Meta.GameMode.Name);
                        }
                    }
                }
            }
        }

        Node(root, out var bottomBar)
            .Mutate(s.BottomBar);
        {
            Node(bottomBar, out var buttonsList)
                .Mutate(s.ButtonBar);
            {
                Node(buttonsList, out var leftButtonsVertical)
                    .Mutate(s.VerticalList)
                    .SizeV((s.ItemWidthL, 0))
                    .InnerSpacingV(s.ItemSpacing);
                {
                    Node(leftButtonsVertical)
                        .Mutate(s.Button)
                        .TextV("Play Selected World")
                        .IsInputDisabledF(() => selected == null)
                        .OnPressF(() => Load(selected!.Paths));

                    Node(leftButtonsVertical, out var leftButtonsHorizontal)
                        .Mutate(s.ButtonRow);
                    {
                        Node(leftButtonsHorizontal)
                            .Mutate(s.Button)
                            .TextV("Edit")
                            .IsInputDisabledF(() => selected == null)
                            .OnPressF(() => PushMenu(root, r => menus.Edit.Create(r, selected!)));

                        Node(leftButtonsHorizontal)
                            .Mutate(s.Button)
                            .TextV("Delete")
                            .IsInputDisabledF(() => selected == null)
                            .OnPressF(() => PushMenu(root, r => menus.Delete.Create(r, selected!)));
                    }
                }

                Node(buttonsList, out var rightButtonsVertical)
                    .Mutate(s.VerticalList)
                    .SizeV((s.ItemWidthL, 0))
                    .InnerSpacingV(s.ItemSpacing);
                {
                    Node(rightButtonsVertical)
                        .Mutate(s.Button)
                        .TextV("Create New World")
                        .OnPressF(() => PushMenu(root, r => menus.New.Create(r, null)));

                    Node(rightButtonsVertical, out var rightButtonsHorizontal)
                        .Mutate(s.ButtonRow);
                    {
                        Node(rightButtonsHorizontal)
                            .Mutate(s.Button)
                            .TextV("Re-Create")
                            .IsInputDisabledF(() => selected == null)
                            .OnPressF(() => PushMenu(root, r => menus.New.Create(r, selected!.Meta)));

                        Node(rightButtonsHorizontal)
                            .Mutate(s.Button)
                            .TextV("Back")
                            .OnPressF(() => PopMenu(root));
                    }
                }
            }
        }
    }
}
