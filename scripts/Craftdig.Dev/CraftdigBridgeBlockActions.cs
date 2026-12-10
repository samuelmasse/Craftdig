namespace Craftdig;

/// <summary>Block inspection and live block-edit actions for Craftdig's AlvorBridge.</summary>
public class CraftdigBridgeBlockActions(CraftdigBridgeLookup lookup)
{
    public void CollectActions(List<BridgeActionInfo> actions, bool isSingleplayer)
    {
        actions.Add(new("inspect_block", "Inspect block and light levels at (x,y,z) or targeted block", "Blocks", [
            new("x", "int", false, "Block X (defaults to crosshair target)", null),
            new("y", "int", false, "Block Y", null),
            new("z", "int", false, "Block Z", null),
        ]));

        if (!isSingleplayer)
            return;

        var blocks = CollectBlockNames();
        actions.Add(new("set_block", "Set the block at integer coordinates in the active dimension", "Blocks", [
            new("x", "int", true, "Block X", null),
            new("y", "int", true, "Block Y", null),
            new("z", "int", true, "Block Z", null),
            new("block", blocks.Length > 0 ? "enum" : "string", true, "Target block (including Air)",
                blocks.Length > 0 ? blocks : null),
        ]));
    }

    public bool TryInvoke(string name, JsonElement args, out BridgeActionResult result)
    {
        switch (name.ToLowerInvariant())
        {
            case "set_block": result = RunSetBlock(args); return true;
            case "inspect_block": result = RunInspectBlock(args); return true;
            default:
                result = null!;
                return false;
        }
    }

    private BridgeActionResult RunSetBlock(JsonElement args)
    {
        var playerScope = lookup.FindActiveScope<PlayerScope>();
        var dimension = playerScope != null ? lookup.FindAncestorScope<DimensionScope>(playerScope) : null;
        var blocks = dimension != null ? lookup.FindService<DimensionBlocks>(dimension) : null;
        var module = lookup.FindActiveScope<ModuleScope>();
        var defs = module != null ? lookup.FindService<ModuleEnts>(module) : null;

        if (dimension == null || blocks == null || defs == null)
            return new(false, "No active dimension block storage.", null);

        if (!TryGetInt(args, "x", out var x) || !TryGetInt(args, "y", out var y) || !TryGetInt(args, "z", out var z))
            return new(false, "Integer parameters 'x', 'y', and 'z' are required.", null);

        var blockName = GetString(args, "block");

        if (string.IsNullOrWhiteSpace(blockName))
            return new(false, "Missing required parameter 'block'.", null);

        var block = FindBlock(defs, blockName.Trim());

        if (block == default)
            return new(false, $"Unknown block '{blockName}'.", null);

        var loc = new Vec3i(x, y, z);

        if (!blocks.TryGet(loc, out var prev))
            return new(false, $"Chunk containing ({x}, {y}, {z}) is not loaded.", null);

        if (prev.HasStationKind && prev.StationKind != StationKind.None && prev != block)
            lookup.FindService<DimensionStations>(dimension)?.Break(loc, prev);

        if (!blocks.TrySet(loc, block))
            return new(false, $"Failed to set block at ({x}, {y}, {z}).", null);

        var prevName = lookup.FormatEntName(prev);
        var nextName = lookup.FormatEntName(block);
        return new(true, $"Set ({x}, {y}, {z}) from {prevName} to {nextName}.", new { x, y, z, previous = prevName, block = nextName });
    }

    private BridgeActionResult RunInspectBlock(JsonElement args)
    {
        var playerScope = lookup.FindActiveScope<PlayerScope>();
        var dimension = playerScope != null ? lookup.FindAncestorScope<DimensionScope>(playerScope) : null;
        var blocks = dimension != null ? lookup.FindService<DimensionBlocks>(dimension) : null;

        if (playerScope == null || dimension == null || blocks == null)
            return new(false, "No active dimension.", null);

        if (!TryResolveLocation(args, playerScope, dimension, out var loc))
            return new(false, "No coordinates provided and player is not targeting a block.", null);

        if (!blocks.TryGet(loc, out var block))
            return new(false, $"Chunk containing ({loc.X}, {loc.Y}, {loc.Z}) is not loaded.", null);

        var lights = lookup.FindService<DimensionLights>(dimension);
        LightLevels levels = default;
        var hasLight = lights != null && lights.TryGet(loc, out levels);
        var stations = lookup.FindService<DimensionStationIndex>(dimension);
        EntMutIdx stationEnt = default;
        var hasStation = stations != null && stations.TryGet(loc, out stationEnt);
        var name = lookup.FormatEntName(block);
        var lightDesc = hasLight ? $"sky={levels.Sky}, block={levels.Block}" : "n/a";
        var msg = $"{name} @ ({loc.X}, {loc.Y}, {loc.Z}) · solid={block.IsSolid} · light({lightDesc})";

        return new(true, msg, new
        {
            x = loc.X,
            y = loc.Y,
            z = loc.Z,
            name,
            moduleName = block.HasModuleName ? block.ModuleName : "",
            solid = block.HasIsSolid && block.IsSolid,
            lightOpacity = block.HasLightOpacity ? block.LightOpacity : (byte)0,
            lightEmission = block.HasLightEmission ? block.LightEmission : (byte)0,
            skyLight = hasLight ? levels.Sky : (int?)null,
            blockLight = hasLight ? levels.Block : (int?)null,
            station = hasStation ? stationEnt.StoredStation.ToString() : null,
        });
    }

    private bool TryResolveLocation(JsonElement args, PlayerScope playerScope, DimensionScope dimension, out Vec3i loc)
    {
        if (TryGetInt(args, "x", out var x) && TryGetInt(args, "y", out var y) && TryGetInt(args, "z", out var z))
        {
            loc = new(x, y, z);
            return true;
        }

        var player = lookup.FindService<PlayerEnt>(playerScope);
        var selected = lookup.FindService<DimensionSelected>(dimension);
        var hit = player != null && player.IsAlive && selected != null ? selected[player] : null;

        if (hit == null)
        {
            loc = default;
            return false;
        }

        loc = hit.Value.Loc;
        return true;
    }

    private string[] CollectBlockNames()
    {
        var module = lookup.FindActiveScope<ModuleScope>();
        var defs = module != null ? lookup.FindService<ModuleEnts>(module) : null;

        if (defs == null)
            return [];

        List<string> names = [];
        HashSet<string> seen = [with(StringComparer.OrdinalIgnoreCase)];

        foreach (var ent in defs.Span)
        {
            if (!ent.HasIsBlock || !ent.IsBlock)
                continue;

            var label = lookup.FormatEntName(ent);

            if (seen.Add(label))
                names.Add(label);
        }

        names.Sort(StringComparer.OrdinalIgnoreCase);
        return [.. names];
    }

    private Ent FindBlock(ModuleEnts defs, string query)
    {
        foreach (var ent in defs.Span)
        {
            if (!ent.HasIsBlock || !ent.IsBlock)
                continue;

            if ((ent.HasName && ent.Name.Equals(query, StringComparison.OrdinalIgnoreCase))
                || (ent.HasModuleName && ent.ModuleName.Equals(query, StringComparison.OrdinalIgnoreCase)))
            {
                return ent;
            }
        }

        return default;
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
