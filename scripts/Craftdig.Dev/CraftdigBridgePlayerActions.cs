namespace Craftdig;

/// <summary>Player movement, game mode, and inventory actions for Craftdig's AlvorBridge.</summary>
public class CraftdigBridgePlayerActions(CraftdigBridgeLookup lookup)
{
    public void CollectActions(List<BridgeActionInfo> actions, bool isSingleplayer)
    {
        actions.Add(new("teleport_player", "Teleport the local player to world coordinates", "Player", [
            new("x", "float", true, "World X", null),
            new("y", "float", true, "World Y", null),
            new("z", "float", true, "World Z (elevation)", null),
            new("yaw", "float", false, "Optional yaw in degrees", null),
            new("pitch", "float", false, "Optional pitch in degrees", null),
        ]));
        actions.Add(new("toggle_fly", "Toggle creative flight on the local player", "Player", []));

        if (!isSingleplayer)
            return;

        actions.Add(new("set_gamemode", "Switch local player between Survival and Creative", "Player", [
            new("mode", "enum", true, "Player abilities mode", ["Survival", "Creative"]),
        ]));

        var items = CollectItemNames();
        actions.Add(new("give_item", "Add a block or item stack to the local player's inventory", "Inventory", [
            new("item", items.Length > 0 ? "enum" : "string", true, "Block or item name", items.Length > 0 ? items : null),
            new("count", "int", false, "Quantity (defaults to max stack)", null),
        ]));
        actions.Add(new("clear_inventory", "Clear local player's hotbar, inventory, craft, and armor slots", "Inventory", []));
    }

    public bool TryInvoke(string name, JsonElement args, out BridgeActionResult result)
    {
        switch (name.ToLowerInvariant())
        {
            case "teleport_player": result = RunTeleportPlayer(args); return true;
            case "set_gamemode": result = RunSetGameMode(args); return true;
            case "toggle_fly": result = RunToggleFly(); return true;
            case "give_item": result = RunGiveItem(args); return true;
            case "clear_inventory": result = RunClearInventory(); return true;
            default:
                result = null!;
                return false;
        }
    }

    private BridgeActionResult RunTeleportPlayer(JsonElement args)
    {
        var playerScope = lookup.FindActiveScope<PlayerScope>();
        var player = playerScope != null ? lookup.FindService<PlayerEnt>(playerScope) : null;

        if (playerScope == null || player == null || !player.IsAlive)
            return new(false, "No live local player Ent.", null);

        if (!TryGetDouble(args, "x", out var x) || !TryGetDouble(args, "y", out var y) || !TryGetDouble(args, "z", out var z))
            return new(false, "Numeric parameters 'x', 'y', and 'z' are required.", null);

        var pos = new Vec3d(x, y, z);
        player.Position = pos;
        player.PrevPosition = pos;
        player.Velocity = default;
        player.BlockSelectionLastComputed = 0;
        ApplyOptionalAngles(args, playerScope, player);
        return new(true, $"Teleported player to {lookup.FormatVec3d(pos)}.", new { x, y, z });
    }

    private void ApplyOptionalAngles(JsonElement args, PlayerScope playerScope, PlayerEnt player)
    {
        var hasYaw = TryGetFloat(args, "yaw", out var yawDeg);
        var hasPitch = TryGetFloat(args, "pitch", out var pitchDeg);

        if (!hasYaw && !hasPitch)
            return;

        var camera = lookup.FindService<PlayerCamera>(playerScope);

        if (camera == null)
            return;

        var rot = camera.Rotation;

        if (hasYaw)
            rot.X = yawDeg * MathF.PI / 180f;

        if (hasPitch)
            rot.Y = Math.Clamp(pitchDeg, -89.5f, 89.5f) * MathF.PI / 180f;

        camera.Rotation = rot;
        camera.ComputeVectors();
        player.LookAt = camera.LookAt.Swizzle();
    }

    private BridgeActionResult RunSetGameMode(JsonElement args)
    {
        var playerScope = lookup.FindActiveScope<PlayerScope>();
        var player = playerScope != null ? lookup.FindService<PlayerEnt>(playerScope) : null;

        if (player == null || !player.IsAlive)
            return new(false, "No live local player Ent.", null);

        var mode = GetString(args, "mode");

        if (string.IsNullOrWhiteSpace(mode))
            return new(false, "Parameter 'mode' must be Survival or Creative.", null);

        var creative = mode.Trim().Equals("creative", StringComparison.OrdinalIgnoreCase);

        if (!creative && !mode.Trim().Equals("survival", StringComparison.OrdinalIgnoreCase))
            return new(false, $"Unknown game mode '{mode}'. Use Survival or Creative.", null);

        player.IsCreativePlayer = creative;

        if (!creative && player.HasIsFlying && player.IsFlying)
            player.IsFlying = false;

        player.InventoryRevision++;
        return new(true, $"Switched player to {(creative ? "Creative" : "Survival")}.", new { creative });
    }

    private BridgeActionResult RunToggleFly()
    {
        var playerScope = lookup.FindActiveScope<PlayerScope>();
        var player = playerScope != null ? lookup.FindService<PlayerEnt>(playerScope) : null;

        if (player == null || !player.IsAlive)
            return new(false, "No live local player Ent.", null);

        var flying = !(player.HasIsFlying && player.IsFlying);
        player.IsFlying = flying;

        if (flying)
            player.Velocity = default;

        return new(true, flying ? "Enabled flight." : "Disabled flight.", new { flying });
    }

    private BridgeActionResult RunGiveItem(JsonElement args)
    {
        var playerScope = lookup.FindActiveScope<PlayerScope>();
        var player = playerScope != null ? lookup.FindService<PlayerEnt>(playerScope) : null;
        var module = lookup.FindActiveScope<ModuleScope>();
        var defs = module != null ? lookup.FindService<ModuleEnts>(module) : null;

        if (player == null || !player.IsAlive || defs == null)
            return new(false, "No live local player or module catalog.", null);

        var itemName = GetString(args, "item");

        if (string.IsNullOrWhiteSpace(itemName))
            return new(false, "Missing required parameter 'item'.", null);

        var item = FindItem(defs, itemName.Trim());

        if (item == default)
            return new(false, $"Unknown item or block '{itemName}'.", null);

        var maxStack = item.HasMaxStack && item.MaxStack > 0 ? item.MaxStack : 1;
        var requested = TryGetInt(args, "count", out var parsedCount) ? parsedCount : maxStack;

        if (requested <= 0 || requested > 2304)
            return new(false, "Parameter 'count' must be between 1 and 2304.", null);

        var given = StoreItemCount(player, item, requested, maxStack);

        if (given == 0)
            return new(false, "Inventory is full.", null);

        player.InventoryRevision++;
        var displayName = lookup.FormatEntName(item);
        return new(true, $"Gave {given}× {displayName}.", new { item = displayName, given, remaining = requested - given });
    }

    private int StoreItemCount(PlayerEnt player, Ent item, int requested, int maxStack)
    {
        var remaining = requested;

        while (remaining > 0)
        {
            var batch = Math.Min(remaining, maxStack);
            var stored = batch - Slots.Store(player, new(item, batch));
            remaining -= stored;

            if (stored == 0)
                break;
        }

        return requested - remaining;
    }

    private BridgeActionResult RunClearInventory()
    {
        var playerScope = lookup.FindActiveScope<PlayerScope>();
        var player = playerScope != null ? lookup.FindService<PlayerEnt>(playerScope) : null;

        if (player == null || !player.IsAlive)
            return new(false, "No live local player Ent.", null);

        player.HotBarSlots = new ItemSlot[Slots.HotBarCount];
        player.InventorySlots = new ItemSlot[Slots.InventoryCount];
        player.ArmorSlots = new ItemSlot[Slots.ArmorCount];
        player.CraftSlots = new ItemSlot[Slots.CraftCount];
        player.Offhand = default;
        player.InventoryRevision++;
        return new(true, "Cleared player inventory.", null);
    }

    private string[] CollectItemNames()
    {
        var module = lookup.FindActiveScope<ModuleScope>();
        var defs = module != null ? lookup.FindService<ModuleEnts>(module) : null;

        if (defs == null)
            return [];

        List<string> names = [];
        HashSet<string> seen = [with(StringComparer.OrdinalIgnoreCase)];

        foreach (var ent in defs.Span)
        {
            if (!ent.HasMaxStack || ent.MaxStack <= 0)
                continue;

            var label = lookup.FormatEntName(ent);

            if (seen.Add(label))
                names.Add(label);
        }

        names.Sort(StringComparer.OrdinalIgnoreCase);
        return [.. names];
    }

    private Ent FindItem(ModuleEnts defs, string query)
    {
        foreach (var ent in defs.Span)
        {
            if (!ent.HasMaxStack || ent.MaxStack <= 0)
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

    private bool TryGetFloat(JsonElement args, string key, out float value)
    {
        value = 0;
        return args.ValueKind == JsonValueKind.Object && args.TryGetProperty(key, out var p)
            && p.ValueKind == JsonValueKind.Number && p.TryGetSingle(out value) && float.IsFinite(value);
    }

    private bool TryGetDouble(JsonElement args, string key, out double value)
    {
        value = 0;
        return args.ValueKind == JsonValueKind.Object && args.TryGetProperty(key, out var p)
            && p.ValueKind == JsonValueKind.Number && p.TryGetDouble(out value) && double.IsFinite(value);
    }
}
