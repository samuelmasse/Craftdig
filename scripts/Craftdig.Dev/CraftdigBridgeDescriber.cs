namespace Craftdig;

/// <summary>Enriches Craftdig Module, World, and Dimension Ents with domain labels, status lines, and relevance.</summary>
public class CraftdigBridgeDescriber(CraftdigBridgeLookup lookup) : IBridgeEntDescriber, IBridgeEntClassifier
{
    public bool TryClassify(InjectorScope scope, Ent ent, out BridgeEntClassification classification)
    {
        if (scope is DimensionScope dimension)
            return TryClassifyDimensionEnt(dimension, ent, out classification);

        if (scope is WorldScope)
            return TryClassifyWorldEnt(ent, out classification);

        if (scope is ModuleScope)
            return TryClassifyModuleEnt(ent, out classification);

        classification = default;
        return false;
    }

    public bool TryDescribe(InjectorScope scope, Ent ent, out BridgeEntDescription description)
    {
        if (scope is DimensionScope dimension)
            return TryDescribeDimensionEnt(dimension, ent, out description);

        if (scope is WorldScope world)
            return TryDescribeWorldEnt(world, ent, out description);

        if (scope is ModuleScope)
            return TryDescribeModuleEnt(ent, out description);

        description = default;
        return false;
    }

    private bool TryDescribeDimensionEnt(DimensionScope scope, Ent ent, out BridgeEntDescription description)
    {
        if (ent.HasIsSection && ent.IsSection)
        {
            description = DescribeSection(ent);
            return true;
        }

        if (ent.HasIsChunk && ent.IsChunk)
        {
            description = DescribeChunk(ent);
            return true;
        }

        if (ent.HasIsPlayer && ent.IsPlayer)
        {
            description = DescribePlayer(scope, ent);
            return true;
        }

        if (ent.HasDroppedItem && ent.DroppedItem != default)
        {
            description = DescribeDroppedItem(ent);
            return true;
        }

        if (ent.HasStoredStation && ent.StoredStation != StationKind.None)
        {
            description = DescribeStation(ent);
            return true;
        }

        if (ent.HasIsBlockParticle && ent.IsBlockParticle)
        {
            description = DescribeBlockParticle(ent);
            return true;
        }

        description = default;
        return false;
    }

    private BridgeEntDescription DescribeSection(Ent ent)
    {
        var sloc = ent.HasSloc ? ent.Sloc : default;
        var label = $"Section ({sloc.X}, {sloc.Y}, {sloc.Z})";
        var quads = ent.HasTerrainMesh ? ent.TerrainMesh.Count / 4 : 0;
        var dirty = ent.HasIsMeshDirty && ent.IsMeshDirty;
        var pending = ent.HasIsMeshPending && ent.IsMeshPending;

        if (quads <= 0 && !dirty && !pending)
            return new(label, "Section", null, "prop", 80);

        List<string> parts = [];

        if (quads > 0)
            parts.Add($"{quads} quads");

        if (pending)
            parts.Add("meshing");

        if (dirty)
            parts.Add("dirty");

        return new(label, "Section", string.Join(" · ", parts), "prop", quads > 0 ? 120 : 95);
    }

    private BridgeEntDescription DescribeChunk(Ent ent)
    {
        var cloc = ent.HasCloc ? ent.Cloc : default;
        var rendered = ent.HasRendered ? BitOperations.PopCount(ent.Rendered) : 0;
        var queued = ent.HasUnrendered ? BitOperations.PopCount(ent.Unrendered) : 0;
        var ready = ent.HasIsReadyToRender && ent.IsReadyToRender;
        List<string> parts = [$"{rendered} rendered"];

        if (queued > 0)
            parts.Add($"{queued} queued");

        if (!ent.HasIsLightReady || !ent.IsLightReady)
            parts.Add("unlit");
        else if (!ready)
            parts.Add("waiting");

        return new($"Chunk ({cloc.X}, {cloc.Y})", "Chunk", string.Join(" · ", parts), "prop", ready ? 210 : 190);
    }

    private BridgeEntDescription DescribePlayer(DimensionScope scope, Ent ent)
    {
        var local = lookup.FindLocalPlayer(scope);
        var isLocal = local != null && local.IsAlive && ent.Equals((Ent)local);
        var id = ent.HasId ? ent.Id : Guid.Empty;
        var label = lookup.ResolvePlayerName(scope, id, isLocal);
        List<string> parts = [];

        if (isLocal)
            parts.Add(ent.HasIsCreativePlayer && ent.IsCreativePlayer ? "Creative" : "Survival");

        if (ent.HasIsFlying && ent.IsFlying)
            parts.Add("Flying");

        if (ent.HasIsSprinting && ent.IsSprinting)
            parts.Add("Sprinting");

        if (ent.HasIsCrouching && ent.IsCrouching)
            parts.Add("Crouching");

        if (ent.HasHotBarSlots)
        {
            var held = Slots.Read(ent.HotBarSlots, ent.HasHotBarIndex ? ent.HotBarIndex : 0);

            if (held != default && held.Count > 0)
                parts.Add(lookup.FormatSlot(held));
        }

        if (ent.HasPosition)
            parts.Add(lookup.FormatVec3d(ent.Position));

        var kind = isLocal ? "Player" : "RemotePlayer";
        var category = isLocal ? "player" : "ally";
        var relevance = isLocal ? 1000 : 920;
        return new(label, kind, JoinParts(parts), category, relevance);
    }

    private BridgeEntDescription DescribeDroppedItem(Ent ent)
    {
        var item = ent.DroppedItem;
        var count = 1 + (ent.HasExtraDropCount ? ent.ExtraDropCount : 0);
        var label = lookup.FormatEntName(item);
        List<string> parts = [$"×{count}"];

        if (ent.HasDropDamage && ent.DropDamage > 0)
            parts.Add($"dmg {ent.DropDamage}");

        if (ent.HasPickup && ent.Pickup != default)
            parts.Add("pickup");

        return new(label, "DroppedItem", string.Join(" · ", parts), "item", 720);
    }

    private BridgeEntDescription DescribeStation(Ent ent)
    {
        var kind = ent.StoredStation;
        var loc = ent.HasPosition ? ent.Position.ToLoc() : default;
        var label = $"{kind} ({loc.X}, {loc.Y}, {loc.Z})";
        var slots = ent.HasStoredSlots ? ent.StoredSlots : null;
        var cap = kind == StationKind.Furnace ? Slots.FurnaceCount : Slots.ChestCount;
        var used = lookup.CountUsedSlots(slots, cap);

        if (kind != StationKind.Furnace)
            return new(label, "Chest", $"{used}/{cap} slots", "machine", 600);

        List<string> parts = [];
        var burnRem = ent.HasBurnRemaining ? ent.BurnRemaining : 0;
        var burnDur = ent.HasBurnDuration ? ent.BurnDuration : 0;
        var cook = ent.HasCookTicks ? ent.CookTicks : 0;

        if (burnRem > 0 && burnDur > 0)
            parts.Add($"Fuel {(burnRem * 100 + burnDur - 1) / burnDur}%");

        if (cook > 0)
            parts.Add($"Cook {cook * 100 / DimensionFurnaces.CookDuration}%");

        parts.Add($"{used}/{cap} slots");
        return new(label, "Furnace", string.Join(" · ", parts), "machine", burnRem > 0 ? 640 : 610);
    }

    private BridgeEntDescription DescribeBlockParticle(Ent ent)
    {
        var mat = ent.HasBlockParticleMaterial ? lookup.FormatEntName(ent.BlockParticleMaterial) : "Block";
        var age = ent.HasBlockParticleAge ? ent.BlockParticleAge : 0;
        var maxAge = ent.HasBlockParticleMaxAge ? ent.BlockParticleMaxAge : 0;
        return new($"{mat} Particle", "Particle", $"age {age}/{maxAge}", "light", 350);
    }

    private bool TryDescribeWorldEnt(WorldScope scope, Ent ent, out BridgeEntDescription description)
    {
        if (ent.HasIsUniverse && ent.IsUniverse)
        {
            var ticks = ent.HasTime ? ent.Time : 0;
            var clock = lookup.FindService<WorldClock>(scope);
            var formatted = lookup.FormatWorldTime(ticks, clock?.DayTicks ?? CraftdigBridgeLookup.DefaultDayTicks);
            description = new("Universe", "Universe", $"{formatted} · tick {ticks}", "machine", 950);
            return true;
        }

        if (ent.HasIsWorldPlayer && ent.IsWorldPlayer)
        {
            var id = ent.HasId ? ent.Id : Guid.Empty;
            var label = lookup.ResolvePlayerName(scope, id, true);
            var dimName = ent.HasWorldDimension && ent.WorldDimension != default
                ? lookup.FormatEntName(ent.WorldDimension)
                : null;
            description = new(label, "WorldPlayer", dimName, "player", 900);
            return true;
        }

        description = default;
        return false;
    }

    private bool TryDescribeModuleEnt(Ent ent, out BridgeEntDescription description)
    {
        var label = lookup.FormatEntName(ent);

        if (ent.HasIsDimension && ent.IsDimension)
        {
            List<string> parts = [];

            if (ent.HasIsPlayerStart && ent.IsPlayerStart)
                parts.Add("Start");

            if (ent.HasHasSkyLight && ent.HasSkyLight)
                parts.Add("SkyLight");

            if (ent.HasArrival)
                parts.Add($"Arrival {lookup.FormatVec3d(ent.Arrival)}");

            description = new(label, "Dimension", JoinParts(parts), "machine", 800);
            return true;
        }

        if (ent.HasIsGameMode && ent.IsGameMode)
        {
            var sub = ent.HasGrantsCreativeAbilities && ent.GrantsCreativeAbilities ? "Creative abilities" : "Standard";
            description = new(label, "GameMode", sub, "machine", 760);
            return true;
        }

        if (ent.HasIsDifficulty && ent.IsDifficulty)
        {
            var sub = ent.HasOrder ? $"Order {ent.Order:0.#}" : null;
            description = new(label, "Difficulty", sub, "machine", 740);
            return true;
        }

        if (ent.HasToolKind && ent.ToolKind != ToolKind.None)
        {
            description = DescribeTool(ent, label);
            return true;
        }

        if (ent.HasIsBlock && ent.IsBlock)
        {
            description = DescribeBlock(ent, label);
            return true;
        }

        description = DescribeItem(ent, label);
        return true;
    }

    private BridgeEntDescription DescribeTool(Ent ent, string label)
    {
        List<string> parts = [];

        if (ent.HasPickaxeTier && ent.PickaxeTier != PickaxeTier.None)
            parts.Add($"tier {ent.PickaxeTier}");

        if (ent.HasMiningSpeed && ent.MiningSpeed > 0f)
            parts.Add($"speed {ent.MiningSpeed:0.#}");

        if (ent.HasDurability && ent.Durability > 0)
            parts.Add($"dur {ent.Durability}");

        return new(label, ent.ToolKind.ToString(), JoinParts(parts), "item", 660);
    }

    private BridgeEntDescription DescribeBlock(Ent ent, string label)
    {
        List<string> parts = [];
        var emission = ent.HasLightEmission ? ent.LightEmission : (byte)0;
        var station = ent.HasStationKind ? ent.StationKind : StationKind.None;

        if (station != StationKind.None)
            parts.Add($"station {station}");
        else if (ent.HasIsCraftingTable && ent.IsCraftingTable)
            parts.Add("crafting table");

        if (emission > 0)
            parts.Add($"light {emission}");

        if (ent.HasBreakTicks && ent.BreakTicks > 0)
            parts.Add($"{ent.BreakTicks}t");

        if (ent.HasSmeltsInto && ent.SmeltsInto != default)
            parts.Add($"smelts → {lookup.FormatEntName(ent.SmeltsInto)}");

        var category = emission > 0 ? "light" : (station != StationKind.None ? "machine" : "prop");
        var kind = station != StationKind.None ? "Station" : (emission > 0 ? "LightBlock" : "Block");
        var relevance = emission > 0 ? 540 : (station != StationKind.None ? 520 : 500);
        return new(label, kind, JoinParts(parts), category, relevance);
    }

    private BridgeEntDescription DescribeItem(Ent ent, string label)
    {
        List<string> parts = [];

        if (ent.HasMaxStack && ent.MaxStack > 0)
            parts.Add($"stack {ent.MaxStack}");

        if (ent.HasFuelTicks && ent.FuelTicks > 0)
            parts.Add($"fuel {ent.FuelTicks}t");

        if (ent.HasModuleName && !string.IsNullOrWhiteSpace(ent.ModuleName) && ent.ModuleName.EndsWith("Group", StringComparison.Ordinal))
            return new(label, "Group", ent.ModuleName, "prop", 450);

        return new(label, "Item", JoinParts(parts), "item", 600);
    }

    private string? JoinParts(List<string> parts) => parts.Count == 0 ? null : string.Join(" · ", parts);

    private bool TryClassifyDimensionEnt(DimensionScope scope, Ent ent, out BridgeEntClassification classification)
    {
        if (ent.IsSection)
        {
            if (ent.TerrainMesh.Count >= 4)
            {
                classification = new("prop", 120);
                return true;
            }

            var dirtyOrPending = ent.IsMeshDirty || ent.IsMeshPending;
            classification = new("prop", dirtyOrPending ? 95 : 80);
            return true;
        }

        if (ent.IsChunk)
        {
            classification = new("prop", ent.IsReadyToRender ? 210 : 190);
            return true;
        }

        if (ent.IsPlayer)
        {
            var local = lookup.FindLocalPlayer(scope);
            var isLocal = local != null && local.IsAlive && ent.Equals((Ent)local);
            classification = new(isLocal ? "player" : "ally", isLocal ? 1000 : 920);
            return true;
        }

        if (ent.DroppedItem != default)
        {
            classification = new("item", 720);
            return true;
        }

        var station = ent.StoredStation;

        if (station != StationKind.None)
        {
            var relevance = station != StationKind.Furnace ? 600 : (ent.BurnRemaining > 0 ? 640 : 610);
            classification = new("machine", relevance);
            return true;
        }

        if (ent.IsBlockParticle)
        {
            classification = new("light", 350);
            return true;
        }

        classification = default;
        return false;
    }

    private bool TryClassifyWorldEnt(Ent ent, out BridgeEntClassification classification)
    {
        if (ent.HasIsUniverse && ent.IsUniverse)
        {
            classification = new("machine", 950);
            return true;
        }

        if (ent.HasIsWorldPlayer && ent.IsWorldPlayer)
        {
            classification = new("player", 900);
            return true;
        }

        classification = default;
        return false;
    }

    private bool TryClassifyModuleEnt(Ent ent, out BridgeEntClassification classification)
    {
        if (ent.HasIsDimension && ent.IsDimension)
        {
            classification = new("machine", 800);
            return true;
        }

        if (ent.HasIsGameMode && ent.IsGameMode)
        {
            classification = new("machine", 760);
            return true;
        }

        if (ent.HasIsDifficulty && ent.IsDifficulty)
        {
            classification = new("machine", 740);
            return true;
        }

        if (ent.HasToolKind && ent.ToolKind != ToolKind.None)
        {
            classification = new("item", 660);
            return true;
        }

        if (ent.HasIsBlock && ent.IsBlock)
        {
            var emission = ent.HasLightEmission ? ent.LightEmission : (byte)0;
            var station = ent.HasStationKind ? ent.StationKind : StationKind.None;
            var category = emission > 0 ? "light" : (station != StationKind.None ? "machine" : "prop");
            var relevance = emission > 0 ? 540 : (station != StationKind.None ? 520 : 500);
            classification = new(category, relevance);
            return true;
        }

        if (ent.HasModuleName && !string.IsNullOrWhiteSpace(ent.ModuleName) && ent.ModuleName.EndsWith("Group", StringComparison.Ordinal))
        {
            classification = new("prop", 450);
            return true;
        }

        classification = new("item", 600);
        return true;
    }
}
