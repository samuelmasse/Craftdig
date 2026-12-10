namespace Craftdig;

/// <summary>Dev-only AlvorBridge action provider exposing world, dimension, time, player, inventory, and block actions.</summary>
public class CraftdigBridgeActions(
    CraftdigBridgeLookup lookup,
    CraftdigBridgePlayerActions playerActions,
    CraftdigBridgeBlockActions blockActions) : IBridgeActionProvider
{
    public void CollectActions(List<BridgeActionInfo> actions)
    {
        var worlds = CollectSavedWorldNames();
        actions.Add(new("open_world", "Open a saved singleplayer world", "World", [
            new("world", worlds.Length > 0 ? "enum" : "string", true, "Saved world folder or display name",
                worlds.Length > 0 ? worlds : null),
        ]));
        actions.Add(new("create_world", "Create and open a new singleplayer world", "World", [
            new("name", "string", true, "World display name", null),
            new("mode", "enum", false, "Game mode", ["Creative", "Survival", "Hardcore"]),
            new("difficulty", "enum", false, "Difficulty tier", ["Normal", "Peaceful", "Easy", "Hard"]),
            new("seed", "int", false, "Optional integer world seed", null),
        ]));
        actions.Add(new("set_render_distance", "Change terrain render distance in chunks", "Graphics", [
            new("chunks", "int", true, "Render radius (2..64)", null),
        ]));

        var worldScope = lookup.FindActiveScope<WorldScope>();

        if (worldScope == null)
            return;

        actions.Add(new("return_to_menu", "Unload active world and return to main menu", "World", []));

        var isSingleplayer = lookup.FindService<WorldSingleplayerSimulation>(worldScope) != null;

        if (isSingleplayer)
        {
            actions.Add(new("set_time", "Set world clock by day preset or exact tick count", "World", [
                new("preset", "enum", false, "Time-of-day preset", ["Dawn", "Noon", "Dusk", "Midnight"]),
                new("ticks", "int", false, "Optional explicit tick count (overrides preset)", null),
            ]));
        }

        if (lookup.FindActiveScope<PlayerScope>() == null)
            return;

        var dims = CollectDimensionNames();
        actions.Add(new("travel_dimension", "Travel local player to another dimension", "World", [
            new("dimension", dims.Length > 0 ? "enum" : "string", isSingleplayer, "Target dimension name", dims.Length > 0 ? dims : null),
        ]));
        playerActions.CollectActions(actions, isSingleplayer);
        blockActions.CollectActions(actions, isSingleplayer);
    }

    public bool TryInvoke(string name, JsonElement args, out BridgeActionResult result)
    {
        switch (name.ToLowerInvariant())
        {
            case "open_world": result = RunOpenWorld(args); return true;
            case "create_world": result = RunCreateWorld(args); return true;
            case "return_to_menu": result = RunReturnToMenu(); return true;
            case "set_render_distance": result = RunSetRenderDistance(args); return true;
            case "set_time": result = RunSetTime(args); return true;
            case "travel_dimension": result = RunTravelDimension(args); return true;
            default:
                return playerActions.TryInvoke(name, args, out result) || blockActions.TryInvoke(name, args, out result);
        }
    }

    private BridgeActionResult RunOpenWorld(JsonElement args)
    {
        var module = lookup.FindActiveScope<ModuleScope>();
        var listAction = module != null ? lookup.FindService<ModuleSingleplayerListWorldsAction>(module) : null;
        var prepare = module != null ? lookup.FindService<ModuleSingleplayerPrepareWorldAction>(module) : null;

        if (module == null || listAction == null || prepare == null)
            return new(false, "ModuleScope is not active.", null);

        var target = GetString(args, "world");

        if (string.IsNullOrWhiteSpace(target))
            return new(false, "Missing required parameter 'world'.", null);

        var trimmed = target.Trim();
        WorldEntry? match = null;

        foreach (var entry in listAction.Run())
        {
            var folder = Path.GetFileName(entry.Dir);

            if (folder.Equals(trimmed, StringComparison.OrdinalIgnoreCase)
                || entry.Meta.Name.Equals(trimmed, StringComparison.OrdinalIgnoreCase))
            {
                match = entry;
                break;
            }
        }

        if (match == null)
            return new(false, $"No saved world matching '{trimmed}'.", null);

        if (lookup.FindActiveScope<WorldScope>() != null)
            lookup.FindService<ModuleReturnToMenuAction>(module)?.Run();

        prepare.Run(match.Paths);
        return new(true, $"Opening world '{match.Meta.Name}'.", new { name = match.Meta.Name, dir = match.Dir });
    }

    private BridgeActionResult RunCreateWorld(JsonElement args)
    {
        var module = lookup.FindActiveScope<ModuleScope>();
        var defs = module != null ? lookup.FindService<ModuleEnts>(module) : null;
        var create = module != null ? lookup.FindService<ModuleSingleplayerCreateWorldAction>(module) : null;
        var prepare = module != null ? lookup.FindService<ModuleSingleplayerPrepareWorldAction>(module) : null;

        if (module == null || defs == null || create == null || prepare == null)
            return new(false, "ModuleScope is not active.", null);

        var name = GetString(args, "name")?.Trim();

        if (string.IsNullOrWhiteSpace(name))
            return new(false, "Missing required string parameter 'name'.", null);

        var modeName = GetString(args, "mode")?.Trim();
        var resolvedMode = string.IsNullOrWhiteSpace(modeName) ? "Creative" : modeName;
        var mode = FindByFlag(defs, resolvedMode, static e => e.HasIsGameMode && e.IsGameMode);

        if (mode == default)
            return new(false, $"Unknown game mode '{modeName}'.", null);

        var diffName = GetString(args, "difficulty")?.Trim();
        var resolvedDiff = string.IsNullOrWhiteSpace(diffName) ? "Normal" : diffName;
        var diff = mode.HasLockedDifficulty && mode.LockedDifficulty != default
            ? mode.LockedDifficulty
            : FindByFlag(defs, resolvedDiff, static e => e.HasIsDifficulty && e.IsDifficulty);

        if (diff == default)
            return new(false, $"Unknown difficulty '{diffName}'.", null);

        var seed = TryGetInt(args, "seed", out var parsedSeed) ? parsedSeed : Random.Shared.Next();

        if (lookup.FindActiveScope<WorldScope>() != null)
            lookup.FindService<ModuleReturnToMenuAction>(module)?.Run();

        var paths = create.Run(new(name, seed, mode, diff));
        prepare.Run(paths);
        var modeLabel = lookup.FormatEntName(mode);
        return new(true, $"Created and opening '{name}' ({modeLabel}, seed {seed}).", new { name, seed, dir = paths.Root });
    }

    private Ent FindByFlag(ModuleEnts defs, string query, Func<Ent, bool> predicate)
    {
        foreach (var ent in defs.Span)
        {
            if (!predicate(ent))
                continue;

            if ((ent.HasName && ent.Name.Equals(query, StringComparison.OrdinalIgnoreCase))
                || (ent.HasModuleName && ent.ModuleName.Equals(query, StringComparison.OrdinalIgnoreCase)))
            {
                return ent;
            }
        }

        return default;
    }

    private BridgeActionResult RunReturnToMenu()
    {
        var module = lookup.FindActiveScope<ModuleScope>();
        var action = module != null ? lookup.FindService<ModuleReturnToMenuAction>(module) : null;

        if (action == null)
            return new(false, "ModuleReturnToMenuAction is unavailable.", null);

        action.Run();
        return new(true, "Returned to main menu.", null);
    }

    private BridgeActionResult RunSetRenderDistance(JsonElement args)
    {
        var app = lookup.FindActiveScope<AppScope>();
        var rd = app != null ? lookup.FindService<AppRenderDistance>(app) : null;

        if (rd == null)
            return new(false, "AppScope is not active.", null);

        if (!TryGetInt(args, "chunks", out var chunks) || chunks < 2 || chunks > 64)
            return new(false, "Parameter 'chunks' must be an integer between 2 and 64.", null);

        rd.Far = chunks;
        return new(true, $"Render distance set to {chunks} chunks.", new { chunks });
    }

    private BridgeActionResult RunSetTime(JsonElement args)
    {
        var world = lookup.FindActiveScope<WorldScope>();
        var universe = world != null ? lookup.FindService<WorldUniverse>(world) : null;
        var clock = world != null ? lookup.FindService<WorldClock>(world) : null;

        if (universe == null || !universe.IsAlive || clock == null)
            return new(false, "No active singleplayer world clock.", null);

        if (TryGetInt(args, "ticks", out var explicitTicks))
        {
            universe.Time = explicitTicks;
            var formatted = lookup.FormatWorldTime(universe.Time, clock.DayTicks);
            return new(true, $"Set world time to {formatted} (tick {universe.Time}).", new { ticks = universe.Time, clock = formatted });
        }

        var preset = GetString(args, "preset");

        if (string.IsNullOrWhiteSpace(preset))
            return new(false, "Provide either 'preset' (Dawn/Noon/Dusk/Midnight) or 'ticks'.", null);

        long offset = preset.Trim().ToLowerInvariant() switch
        {
            "dawn" => 0,
            "noon" => 6_000,
            "dusk" => 12_000,
            "midnight" => 18_000,
            _ => -1,
        };

        if (offset < 0)
            return new(false, $"Unknown time preset '{preset}'. Use Dawn, Noon, Dusk, or Midnight.", null);

        var dayTicks = clock.DayTicks > 0 ? clock.DayTicks : CraftdigBridgeLookup.DefaultDayTicks;
        var dayStart = (universe.Time / dayTicks) * dayTicks;
        universe.Time = dayStart + offset;
        var text = lookup.FormatWorldTime(universe.Time, dayTicks);
        return new(true, $"Set world time to {preset} ({text}, tick {universe.Time}).", new { ticks = universe.Time, clock = text });
    }

    private BridgeActionResult RunTravelDimension(JsonElement args)
    {
        var playerScope = lookup.FindActiveScope<PlayerScope>();

        if (playerScope == null)
            return new(false, "No active PlayerScope.", null);

        var travel = lookup.FindService<PlayerSingleplayerTravel>(playerScope);

        if (travel == null)
            return TryCycleMultiplayerDimension();

        var module = lookup.FindActiveScope<ModuleScope>();
        var defs = module != null ? lookup.FindService<ModuleEnts>(module) : null;
        var currentDim = lookup.FindAncestorScope<DimensionScope>(playerScope);
        var currentDef = currentDim != null ? lookup.FindService<DimensionEnt>(currentDim) : null;

        if (defs == null || currentDef == null)
            return new(false, "Active dimension definitions unavailable.", null);

        var name = GetString(args, "dimension");
        var target = string.IsNullOrWhiteSpace(name) ? currentDef.NextDevDimension : FindDimension(defs, name.Trim());

        if (target == default)
            return new(false, $"Unknown dimension '{name}'.", null);

        if (target == (Ent)currentDef)
            return new(false, $"Player is already in {lookup.FormatEntName(target)}.", null);

        var targetName = lookup.FormatEntName(target);

        if (travel.TryTravelNow(target))
            return new(true, $"Traveling to {targetName}.", new { dimension = targetName });

        travel.Request(target);
        return new(true, $"Queued travel to {targetName} (waiting for arrival chunks).", new { dimension = targetName, queued = true });
    }

    private BridgeActionResult TryCycleMultiplayerDimension()
    {
        var world = lookup.FindActiveScope<WorldScope>();
        var socket = world != null ? lookup.FindService<WorldSocket>(world) : null;

        if (socket == null)
            return new(false, "Dimension travel is unavailable in this session.", null);

        socket.Send<DevCycleDimensionCommand>();
        return new(true, "Sent DevCycleDimensionCommand to multiplayer server.", null);
    }

    private Ent FindDimension(ModuleEnts defs, string query) =>
        FindByFlag(defs, query, static e => e.HasIsDimension && e.IsDimension);

    private string[] CollectSavedWorldNames()
    {
        var module = lookup.FindActiveScope<ModuleScope>();
        var listAction = module != null ? lookup.FindService<ModuleSingleplayerListWorldsAction>(module) : null;

        if (listAction == null)
            return [];

        var worlds = listAction.Run();
        var names = new string[worlds.Count];

        for (var i = 0; i < worlds.Count; i++)
            names[i] = Path.GetFileName(worlds[i].Dir);

        return names;
    }

    private string[] CollectDimensionNames()
    {
        var module = lookup.FindActiveScope<ModuleScope>();
        var defs = module != null ? lookup.FindService<ModuleEnts>(module) : null;

        if (defs == null)
            return [];

        List<string> names = [];

        foreach (var ent in defs.Span)
        {
            if (ent.HasIsDimension && ent.IsDimension)
                names.Add(lookup.FormatEntName(ent));
        }

        return [.. names];
    }

    private string? GetString(JsonElement args, string key) =>
        args.ValueKind == JsonValueKind.Object && args.TryGetProperty(key, out var p) && p.ValueKind == JsonValueKind.String
            ? p.GetString()
            : null;

    private bool TryGetInt(JsonElement args, string key, out int value)
    {
        value = 0;
        return args.ValueKind == JsonValueKind.Object && args.TryGetProperty(key, out var p)
            && p.ValueKind == JsonValueKind.Number && p.TryGetInt32(out value);
    }
}
