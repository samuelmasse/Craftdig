namespace Craftdig;

/// <summary>Builds AlvorBridge section payloads for Craftdig <see cref="ModuleScope"/> and <see cref="WorldScope"/>.</summary>
public class CraftdigBridgeCatalogSections(CraftdigBridgeLookup lookup)
{
    public object BuildCatalogPayload(ModuleScope scope)
    {
        var ents = lookup.FindService<ModuleEnts>(scope);
        var woods = lookup.FindService<ModuleWoods>(scope);
        var mining = lookup.FindService<ModuleMining>(scope);
        var tools = lookup.FindService<ModuleTools>(scope);
        var recipes = lookup.FindService<ModuleCraftingRecipes>(scope);
        var mods = lookup.FindService<ModuleMods>(scope);

        CountModuleKinds(ents, out var dimensions, out var blocks, out var items);
        var summary = new Dictionary<string, object?>
        {
            ["Definitions"] = ents?.Span.Length ?? 0,
            ["Dimensions"] = dimensions,
            ["Blocks"] = blocks,
            ["Items"] = items,
            ["Tools"] = tools?.All.Length ?? 0,
            ["Woods"] = woods?.All.Length ?? 0,
            ["Ores"] = mining?.Ores.Length ?? 0,
            ["Recipes"] = recipes?.All.Length ?? 0,
            ["Mods"] = mods?.Entries.Length ?? 0,
        };

        List<object> tables =
        [
            Table("Dimensions", ["Name", "ModuleName", "Start", "SkyLight", "Arrival", "NextDev"], BuildDimensionCatalogRows(ents)),
            Table("Wood Families", ["Species", "Dimension", "Weight", "Log", "Planks", "Table"], BuildWoodRows(woods)),
            Table("Ore Deposits", ["Ore", "Dimension", "Pickaxe", "Ceiling", "Attempts", "Radius"], BuildOreRows(mining)),
            Table("Tools", ["Material", "Name", "Kind", "Speed", "Durability"], BuildToolRows(tools)),
            Table("Crafting Recipes", ["Result", "Count", "Shape", "Ingredients"], BuildRecipeRows(recipes)),
            Table("Loaded Mods", ["Loader", "Root"], BuildModRows(mods)),
        ];

        return new { summary, tables };
    }

    public Dictionary<string, object?> BuildWorldPayload(WorldScope scope)
    {
        var meta = lookup.FindService<WorldMeta>(scope);
        var paths = lookup.FindService<WorldPaths>(scope);
        var clock = lookup.FindService<WorldClock>(scope);
        var sky = lookup.FindService<WorldSky>(scope);
        var tick = lookup.FindService<WorldTick>(scope);
        var dimensions = lookup.FindService<WorldDimensions>(scope);
        var entArena = lookup.FindService<WorldEntArena>(scope);
        var isSingleplayer = lookup.FindService<WorldSingleplayerSimulation>(scope) != null;
        var multiplayer = lookup.FindService<WorldMultiplayerRuntime>(scope);
        var roster = lookup.FindService<WorldIdentityCache>(scope);

        var data = new Dictionary<string, object?>
        {
            ["Name"] = meta?.Name ?? "(multiplayer)",
            ["Session"] = isSingleplayer ? "Singleplayer" : "Multiplayer",
            ["Seed"] = meta?.Seed.ToString(CultureInfo.InvariantCulture) ?? "n/a",
            ["GameMode"] = meta != null ? lookup.FormatEntName(meta.GameMode) : "n/a",
            ["Difficulty"] = meta != null ? lookup.FormatEntName(meta.Difficulty) : "n/a",
            ["WorldTime"] = clock != null ? $"{lookup.FormatWorldTime(clock.Time, clock.DayTicks)} (tick {clock.Time})" : "n/a",
            ["SkyStrength"] = sky != null ? Math.Round(sky.Strength, 3) : 0f,
            ["TickRate"] = tick != null ? $"{tick.Rate:0.#} TPS (speed {tick.Speed:0.##}x)" : "n/a",
            ["LoadedDimensions"] = dimensions != null ? dimensions.Loaded.Count : lookup.FindActiveScopes<DimensionScope>().Count,
            ["WorldEnts"] = entArena?.Allocated ?? 0,
            ["SaveRoot"] = paths?.Root ?? "n/a",
        };

        if (multiplayer != null)
            data["Connected"] = multiplayer.Connected;

        if (roster != null)
            data["OnlinePlayers"] = roster.OnlinePlayers.Count;

        return data;
    }

    public object BuildDimensionsPayload(WorldScope scope)
    {
        var scopes = lookup.FindActiveScopes<DimensionScope>();
        List<object[]> rows = [];
        var totalChunks = 0;
        var totalRendered = 0;
        var totalEnts = 0;
        long totalSvbUsed = 0;

        foreach (var dim in scopes)
        {
            if (lookup.FindAncestorScope<WorldScope>(dim) != scope)
                continue;

            var def = lookup.FindService<DimensionEnt>(dim);
            var chunks = lookup.FindService<DimensionChunkBag>(dim);
            var pending = lookup.FindService<DimensionChunkPending>(dim);
            var entArena = lookup.FindService<DimensionEntArena>(dim);
            var stations = lookup.FindService<DimensionStationIndex>(dim);
            var svb = lookup.FindService<DimensionSharedVertexBuffer>(dim);
            var hasLocal = lookup.FindChildScope<PlayerScope>(dim) != null;

            CountChunkSections(chunks, out var ready, out var rendered, out var queued);
            var chunkCount = chunks?.Count ?? 0;
            var entCount = entArena?.Allocated ?? 0;
            var svbUsed = svb?.Allocator.Used ?? 0;
            totalChunks += chunkCount;
            totalRendered += rendered;
            totalEnts += entCount;
            totalSvbUsed += svbUsed;

            rows.Add([
                def != null ? lookup.FormatEntName(def) : "Dimension",
                hasLocal ? "Viewed" : "Background",
                def != null && def.HasSkyLight ? "Yes" : "No",
                $"{ready}/{chunkCount}",
                pending?.Count ?? 0,
                rendered,
                queued,
                entCount,
                stations?.All.Count ?? 0,
                lookup.FormatBytes(svbUsed),
            ]);
        }

        var summary = new Dictionary<string, object?>
        {
            ["Dimensions"] = rows.Count,
            ["TotalChunks"] = totalChunks,
            ["RenderedSections"] = totalRendered,
            ["ActiveEnts"] = totalEnts,
            ["TotalSvbUsed"] = lookup.FormatBytes(totalSvbUsed),
        };

        string[] columns = ["Dimension", "View", "SkyLight", "Ready/Chunks", "Pending", "Rendered", "Queued", "Ents", "Stations", "SVB"];
        object[] tables = [Table("Loaded Dimensions", columns, rows)];
        return new { summary, tables };
    }

    private object Table(string title, string[] columns, List<object[]> rows) => new { title, columns, rows };

    public object BuildRosterPayload(WorldScope scope)
    {
        var cache = lookup.FindService<WorldIdentityCache>(scope);
        List<object[]> rows = [];

        if (cache != null)
        {
            foreach (var snapshot in cache.Players.Values)
            {
                var name = !string.IsNullOrWhiteSpace(snapshot.Username)
                    ? snapshot.Username
                    : snapshot.DevelopmentName ?? "(unnamed)";
                rows.Add([name, snapshot.Status.ToString(), snapshot.IsOnline, snapshot.EntPresent, snapshot.PlayerId.ToString()]);
            }
        }

        var summary = new Dictionary<string, object?>
        {
            ["OnlinePlayers"] = cache?.OnlinePlayers.Count ?? 0,
            ["TrackedSnapshots"] = rows.Count,
        };

        object[] tables =
        [
            new { title = "Players", columns = new[] { "Name", "Identity", "Online", "EntPresent", "PlayerId" }, rows },
        ];

        return new { summary, tables };
    }

    private void CountModuleKinds(ModuleEnts? ents, out int dimensions, out int blocks, out int items)
    {
        dimensions = 0;
        blocks = 0;
        items = 0;

        if (ents == null)
            return;

        foreach (var ent in ents.Span)
        {
            if (ent.HasIsDimension && ent.IsDimension)
                dimensions++;
            else if (ent.HasIsBlock && ent.IsBlock)
                blocks++;
            else if ((!ent.HasIsGameMode || !ent.IsGameMode) && (!ent.HasIsDifficulty || !ent.IsDifficulty))
                items++;
        }
    }

    private List<object[]> BuildDimensionCatalogRows(ModuleEnts? ents)
    {
        List<object[]> rows = [];

        if (ents == null)
            return rows;

        foreach (var ent in ents.Span)
        {
            if (!ent.HasIsDimension || !ent.IsDimension)
                continue;

            rows.Add([
                lookup.FormatEntName(ent),
                ent.HasModuleName ? ent.ModuleName : "",
                ent.HasIsPlayerStart && ent.IsPlayerStart ? "Yes" : "No",
                ent.HasHasSkyLight && ent.HasSkyLight ? "Yes" : "No",
                ent.HasArrival ? lookup.FormatVec3d(ent.Arrival) : "-",
                ent.HasNextDevDimension && ent.NextDevDimension != default ? lookup.FormatEntName(ent.NextDevDimension) : "-",
            ]);
        }

        return rows;
    }

    private List<object[]> BuildWoodRows(ModuleWoods? woods)
    {
        List<object[]> rows = [];

        if (woods == null)
            return rows;

        foreach (var w in woods.All)
        {
            rows.Add([
                w.Name,
                lookup.FormatEntName(w.Dimension),
                w.TreeWeight,
                lookup.FormatEntName(w.Log),
                lookup.FormatEntName(w.Planks),
                lookup.FormatEntName(w.CraftingTable),
            ]);
        }

        return rows;
    }

    private List<object[]> BuildOreRows(ModuleMining? mining)
    {
        List<object[]> rows = [];

        if (mining == null)
            return rows;

        foreach (var o in mining.Ores)
        {
            var tier = o.Block.HasRequiredPickaxe ? o.Block.RequiredPickaxe.ToString() : "None";
            rows.Add([o.Name, lookup.FormatEntName(o.Dimension), tier, o.Ceiling, o.Attempts, o.Radius]);
        }

        return rows;
    }

    private List<object[]> BuildToolRows(ModuleTools? tools)
    {
        List<object[]> rows = [];

        if (tools == null)
            return rows;

        foreach (var t in tools.All)
        {
            var kind = t.Item.HasToolKind ? t.Item.ToolKind.ToString() : "None";
            var speed = t.Item.HasMiningSpeed ? t.Item.MiningSpeed : 0f;
            var dur = t.Item.HasDurability ? t.Item.Durability : 0;
            rows.Add([t.Material, lookup.FormatEntName(t.Item), kind, speed, dur]);
        }

        return rows;
    }

    private List<object[]> BuildRecipeRows(ModuleCraftingRecipes? recipes)
    {
        List<object[]> rows = [];

        if (recipes == null)
            return rows;

        foreach (var r in recipes.All)
        {
            var shape = r.Size == default ? "Shapeless" : $"{r.Size.X}×{r.Size.Y}";
            List<string> ingredients = [];

            foreach (var p in r.Pattern)
            {
                if (p != default)
                    ingredients.Add(lookup.FormatEntName(p));
            }

            rows.Add([lookup.FormatEntName(r.Result), r.Count, shape, string.Join(", ", ingredients)]);
        }

        return rows;
    }

    private List<object[]> BuildModRows(ModuleMods? mods)
    {
        List<object[]> rows = [];

        if (mods == null)
            return rows;

        foreach (var m in mods.Entries)
            rows.Add([m.Loader.Name, m.Root ?? "(none)"]);

        return rows;
    }

    private void CountChunkSections(DimensionChunkBag? chunks, out int ready, out int rendered, out int queued)
    {
        ready = 0;
        rendered = 0;
        queued = 0;

        if (chunks == null)
            return;

        foreach (var chunk in chunks.Ents)
        {
            if (chunk.HasIsReadyToRender && chunk.IsReadyToRender)
                ready++;

            if (chunk.HasRendered)
                rendered += BitOperations.PopCount(chunk.Rendered);

            if (chunk.HasUnrendered)
                queued += BitOperations.PopCount(chunk.Unrendered);
        }
    }
}
