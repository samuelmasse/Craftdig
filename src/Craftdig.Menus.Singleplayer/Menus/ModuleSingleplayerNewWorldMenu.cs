namespace Craftdig;

[Module]
public class ModuleSingleplayerNewWorldMenu(
    RootText text,
    AppStyle s,
    ModuleEnts ents,
    ModuleSingleplayerCreateWorldAction singleplayerCreateWorldAction,
    ModuleSingleplayerPrepareWorldAction singleplayerPrepareWorldAction)
{
    public void Create(EntMut root) => Create(root, null);

    public void Create(EntMut root, WorldMeta? template)
    {
        var gameModes = ents.Where(x => x.IsGameMode).OrderBy(x => x.Order).ToList();
        var difficulties = ents.Where(x => x.IsDifficulty).OrderBy(x => x.Order).ToList();

        string defaultName = "New World";
        var name = new StringBuilder(template?.Name ?? defaultName);
        var seed = new StringBuilder(template != null ? template.Seed.ToString() : string.Empty);
        int gameModeIndex = template != null ? gameModes.IndexOf(template.GameMode) : 0;
        int difficultyIndex = template != null ? difficulties.IndexOf(template.Difficulty) : 0;

        Node(root, out var form)
            .Mutate(s.Form)
            .OffsetV((0, s.ItemHeight));
        {
            Node(form)
                .Mutate(s.Label)
                .TextV("World Name");

            Node(form)
                .Mutate(s.Textbox)
                .TextboxMaxLengthV(29)
                .TextboxStringBuilderV(name)
                .IsInitialFocusV(true);

            Node(form)
                .Mutate(s.Label)
                .TextV("Seed");

            Node(form)
                .Mutate(s.Textbox)
                .TextboxMaxLengthV(29)
                .TextboxStringBuilderV(seed);

            Node(form)
                .Mutate(s.Button)
                .OnPressF(() => gameModeIndex = (gameModeIndex + 1) % gameModes.Count)
                .TextF(() => text.Format("Game Mode: {0}", gameModes[gameModeIndex].Name));

            Node(form)
                .Mutate(s.Button)
                .OnPressF(() =>
                {
                    if (gameModes[gameModeIndex].LockedDifficulty == default)
                        difficultyIndex = (difficultyIndex + 1) % difficulties.Count;
                })
                .TextF(() => text.Format("Difficulty: {0}", gameModes[gameModeIndex].LockedDifficulty == default ?
                    difficulties[difficultyIndex].Name :
                    gameModes[gameModeIndex].LockedDifficulty.Name))
                .IsInputDisabledF(() => gameModes[gameModeIndex].LockedDifficulty != default);
        }

        Node(root, out var bottomBar)
            .Mutate(s.BottomBar)
            .SizeV((0, s.BarHeight - s.ItemHeight));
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
                        .OnPressF(() =>
                        {
                            string worldName = name.ToString();
                            string worldSeed = seed.ToString();
                            var gameMode = gameModes[gameModeIndex];
                            var difficulty = difficulties[difficultyIndex];

                            if (string.IsNullOrEmpty(worldName))
                                worldName = defaultName;

                            if (gameMode.LockedDifficulty != default)
                                difficulty = gameMode.LockedDifficulty;

                            if (!int.TryParse(worldSeed, out int numberSeed))
                            {
                                if (string.IsNullOrEmpty(worldSeed))
                                    numberSeed = new Random().Next();
                                else
                                {
                                    Span<byte> bytes = stackalloc byte[Encoding.UTF8.GetByteCount(worldSeed)];
                                    Encoding.UTF8.GetBytes(worldSeed, bytes);
                                    numberSeed = (int)XxHash3.HashToUInt64(bytes);
                                }
                            }

                            var paths = singleplayerCreateWorldAction.Run(new(worldName, numberSeed, gameMode, difficulty));
                            singleplayerPrepareWorldAction.Run(paths);
                        })
                        .TextV("Create New World")
                        .Mutate(s.Button);
                }

                Node(buttonsList, out var rightButtonsVertical)
                    .Mutate(s.VerticalList)
                    .SizeV((s.ItemWidthL, 0))
                    .InnerSpacingV(s.ItemSpacing);
                {
                    Node(rightButtonsVertical)
                        .OnPressF(() => PopMenu(root))
                        .TextV("Cancel")
                        .Mutate(s.Button);
                }
            }
        }
    }
}
