namespace Craftdig;

/// <summary>Builds AlvorBridge section payloads for Craftdig <see cref="DimensionScope"/> and <see cref="PlayerScope"/>.</summary>
public class CraftdigBridgePlaySections(CraftdigBridgeLookup lookup)
{
    public Dictionary<string, object?> BuildDimensionPayload(DimensionScope scope)
    {
        var instances = scope.SnapshotInstances();
        var def = lookup.FindService<DimensionEnt>(instances);
        var chunks = lookup.FindService<DimensionChunkBag>(instances);
        var pending = lookup.FindService<DimensionChunkPending>(instances);
        var entArena = lookup.FindService<DimensionEntArena>(instances);
        var chunkArena = lookup.FindService<DimensionChunkArena>(instances);
        var players = lookup.FindService<DimensionPlayerBag>(instances);
        var rigids = lookup.FindService<DimensionRigidBag>(instances);
        var particles = lookup.FindService<DimensionBlockParticleBag>(instances);
        var stations = lookup.FindService<DimensionStationIndex>(instances);
        var svb = lookup.FindService<DimensionSharedVertexBuffer>(instances);

        CountChunkDetails(chunks, out var ready, out var lit, out var rendered, out var queued, out var quads);
        var drops = CountDroppedItems(rigids);

        return new()
        {
            ["Name"] = def != null ? lookup.FormatEntName(def) : "Dimension",
            ["ModuleName"] = def != null && def.HasModuleName ? def.ModuleName : "n/a",
            ["HasSkyLight"] = def != null && def.HasSkyLight,
            ["Arrival"] = def != null && def.HasArrival ? lookup.FormatVec3d(def.Arrival) : "n/a",
            ["NextDevDimension"] = def != null && def.HasNextDevDimension && def.NextDevDimension != default
                ? lookup.FormatEntName(def.NextDevDimension)
                : "none",
            ["LoadedChunks"] = chunks?.Count ?? 0,
            ["ReadyChunks"] = ready,
            ["LitChunks"] = lit,
            ["PendingChunks"] = pending?.Count ?? 0,
            ["RenderedSections"] = rendered,
            ["QueuedSections"] = queued,
            ["TerrainQuads"] = quads,
            ["ChunkArenaEnts"] = chunkArena?.Allocated ?? 0,
            ["ActiveEnts"] = entArena?.Allocated ?? 0,
            ["Players"] = players?.Count ?? 0,
            ["DroppedItems"] = drops,
            ["PlacedStations"] = stations?.All.Count ?? 0,
            ["BlockParticles"] = particles?.Count ?? 0,
            ["SvbUsed"] = svb != null ? $"{lookup.FormatBytes(svb.Allocator.Used)} / {lookup.FormatBytes(svb.Size)}" : "n/a",
            ["SvbAllocations"] = svb?.Allocator.Allocations.Length ?? 0,
            ["SvbFreeBlocks"] = svb?.Allocator.FreeBlockCount ?? 0,
        };
    }

    public object BuildStationsPayload(DimensionScope scope)
    {
        var index = lookup.FindService<DimensionStationIndex>(scope);
        List<object[]> rows = [];
        var chests = 0;
        var furnaces = 0;
        var burning = 0;

        if (index != null)
        {
            foreach (var station in index.All)
            {
                var kind = station.StoredStation;

                if (kind == StationKind.Chest)
                    chests++;
                else if (kind == StationKind.Furnace)
                {
                    furnaces++;

                    if (station.BurnRemaining > 0)
                        burning++;
                }

                rows.Add(BuildStationRow(station));
            }
        }

        var summary = new Dictionary<string, object?>
        {
            ["TotalStations"] = rows.Count,
            ["Chests"] = chests,
            ["Furnaces"] = furnaces,
            ["BurningFurnaces"] = burning,
        };

        object[] tables =
        [
            new { title = "Placed Stations", columns = new[] { "Kind", "Location", "Slots", "Fuel", "Cook", "Contents" }, rows },
        ];

        return new { summary, tables };
    }

    public Dictionary<string, object?> BuildPlayerPayload(PlayerScope scope)
    {
        var playerInstances = scope.SnapshotInstances();
        var player = lookup.FindService<PlayerEnt>(playerInstances);
        var camera = lookup.FindService<PlayerCamera>(playerInstances);
        var perspective = lookup.FindService<PlayerPerspective>(playerInstances);
        var metrics = lookup.FindService<PlayerMetrics>(playerInstances);
        var common = lookup.FindService<PlayerCommonState>(playerInstances);
        var menus = lookup.FindService<PlayerMenuController>(playerInstances);
        var dimension = lookup.FindAncestorScope<DimensionScope>(scope);
        var dimInstances = dimension != null ? dimension.SnapshotInstances() : [];
        var dimDef = lookup.FindService<DimensionEnt>(dimInstances);
        var selected = lookup.FindService<DimensionSelected>(dimInstances);
        var blocks = lookup.FindService<DimensionBlocks>(dimInstances);
        var lights = lookup.FindService<DimensionLights>(dimInstances);

        var pos = player != null && player.IsAlive && player.HasPosition ? player.Position : default;
        var blockLoc = pos.ToLoc();
        var cloc = blockLoc.Xy.ToCloc();
        var sloc = blockLoc.ToSloc();
        var held = player != null && player.IsAlive && player.HasHotBarSlots
            ? Slots.Read(player.HotBarSlots, player.HasHotBarIndex ? player.HotBarIndex : 0)
            : default;

        var targetText = FormatTarget(player, selected, blocks, lights);
        var feetLight = lights != null && lights.TryGet(blockLoc, out var lv) ? $"sky {lv.Sky} / block {lv.Block}" : "n/a";

        var mode = player is { IsAlive: true } live && live.HasIsCreativePlayer && live.IsCreativePlayer ? "Creative" : "Survival";
        var state = common == null
            ? "Active"
            : (common.Paused ? "Paused (Menu)" : (menus is { InventoryOpen: true } ? "Inventory Open" : "Playing"));

        return new()
        {
            ["Dimension"] = dimDef != null ? lookup.FormatEntName(dimDef) : "n/a",
            ["GameMode"] = mode,
            ["State"] = state,
            ["Position"] = lookup.FormatVec3d(pos),
            ["BlockCoord"] = $"({blockLoc.X}, {blockLoc.Y}, {blockLoc.Z})",
            ["Chunk"] = $"({cloc.X}, {cloc.Y})",
            ["Section"] = $"({sloc.X}, {sloc.Y}, {sloc.Z})",
            ["LightAtEye"] = feetLight,
            ["Velocity"] = player != null && player.IsAlive && player.HasVelocity ? lookup.FormatVec3d(player.Velocity) : "(0, 0, 0)",
            ["LookAt"] = player != null && player.IsAlive && player.HasLookAt ? FormatVec3(player.LookAt) : "n/a",
            ["CameraRotation"] = camera != null ? FormatVec3(camera.Rotation) : "n/a",
            ["Fov"] = perspective != null ? $"{perspective.Fov:0.#}°" : "n/a",
            ["Flying"] = player != null && player.IsAlive && player.HasIsFlying && player.IsFlying,
            ["Sprinting"] = player != null && player.IsAlive && player.HasIsSprinting && player.IsSprinting,
            ["Crouching"] = player != null && player.IsAlive && player.HasIsCrouching && player.IsCrouching,
            ["HotBarSlot"] = player != null && player.IsAlive && player.HasHotBarIndex ? player.HotBarIndex : 0,
            ["HeldItem"] = lookup.FormatSlot(held),
            ["TargetedBlock"] = targetText,
            ["OpenStation"] = player != null && player.IsAlive && player.HasOpenStation ? player.OpenStation.ToString() : "None",
            ["Tps"] = metrics?.TickMetricWindow.Value.Ticks ?? 0,
            ["TickMaxMs"] = metrics != null ? Math.Round(metrics.TickMetric.Value.Max, 3) : 0,
            ["RenderMaxMs"] = metrics != null ? Math.Round(metrics.RenderMetric.Value.Max, 3) : 0,
        };
    }

    public object BuildInventoryPayload(PlayerScope scope)
    {
        var player = lookup.FindService<PlayerEnt>(scope);

        if (player == null || !player.IsAlive)
            return new { summary = new Dictionary<string, object?> { ["Status"] = "Unavailable" }, tables = Array.Empty<object>() };

        var hotbar = player.HasHotBarSlots ? player.HotBarSlots : null;
        var inv = player.HasInventorySlots ? player.InventorySlots : null;
        var armor = player.HasArmorSlots ? player.ArmorSlots : null;
        var selectedIdx = player.HasHotBarIndex ? player.HotBarIndex : 0;

        var summary = new Dictionary<string, object?>
        {
            ["HotBarUsed"] = $"{lookup.CountUsedSlots(hotbar, Slots.HotBarCount)}/{Slots.HotBarCount}",
            ["InventoryUsed"] = $"{lookup.CountUsedSlots(inv, Slots.InventoryCount)}/{Slots.InventoryCount}",
            ["ArmorUsed"] = $"{lookup.CountUsedSlots(armor, Slots.ArmorCount)}/{Slots.ArmorCount}",
            ["SelectedSlot"] = selectedIdx,
            ["Revision"] = player.HasInventoryRevision ? player.InventoryRevision : 0,
        };

        List<object> tables =
        [
            Table("HotBar", ["Slot", "Item", "Count", "Damage", "Selected"], BuildSlotRows(hotbar, Slots.HotBarCount, selectedIdx)),
            Table("Inventory", ["Slot", "Item", "Count", "Damage"], BuildNonEmptySlotRows(inv, Slots.InventoryCount)),
            Table("Armor", ["Slot", "Item", "Count", "Damage"], BuildSlotRowsNoSelect(armor, Slots.ArmorCount)),
        ];

        if (player.HasOpenStation && player.OpenStation != StationKind.None && player.HasStationSlotCount && player.StationSlotCount > 0)
        {
            var stationSlots = player.HasStationViewSlots ? player.StationViewSlots : null;
            tables.Add(Table($"Open {player.OpenStation}", ["Slot", "Item", "Count", "Damage"],
                BuildNonEmptySlotRows(stationSlots, player.StationSlotCount)));
        }

        return new { summary, tables };
    }

    private object Table(string title, string[] columns, List<object[]> rows) => new { title, columns, rows };

    private object[] BuildStationRow(EntMutIdx station)
    {
        var kind = station.StoredStation;
        var loc = station.Position.ToLoc();
        var cap = kind == StationKind.Furnace ? Slots.FurnaceCount : Slots.ChestCount;
        var used = lookup.CountUsedSlots(station.StoredSlots, cap);
        var fuelText = kind == StationKind.Furnace && station.BurnDuration > 0 && station.BurnRemaining > 0
            ? $"{(station.BurnRemaining * 100 + station.BurnDuration - 1) / station.BurnDuration}%"
            : "-";
        var cookText = kind == StationKind.Furnace && station.CookTicks > 0
            ? $"{station.CookTicks * 100 / DimensionFurnaces.CookDuration}%"
            : "-";
        var contents = SummarizeSlots(station.StoredSlots, cap);
        return [kind.ToString(), $"({loc.X}, {loc.Y}, {loc.Z})", $"{used}/{cap}", fuelText, cookText, contents];
    }

    private string SummarizeSlots(ItemSlot[]? slots, int cap)
    {
        if (slots == null)
            return "(empty)";

        List<string> items = [];
        var len = Math.Min(slots.Length, cap);

        for (var i = 0; i < len && items.Count < 4; i++)
        {
            if (slots[i] != default && slots[i].Count > 0)
                items.Add(lookup.FormatSlot(slots[i]));
        }

        return items.Count == 0 ? "(empty)" : string.Join(", ", items);
    }

    private string FormatTarget(PlayerEnt? player, DimensionSelected? selected, DimensionBlocks? blocks, DimensionLights? lights)
    {
        if (player == null || !player.IsAlive || selected == null)
            return "none";

        var hit = selected[player];

        if (hit == null)
            return "none";

        var loc = hit.Value.Loc;
        var name = blocks != null && blocks.TryGet(loc, out var blk) ? lookup.FormatEntName(blk) : "?";
        var face = loc + hit.Value.Normal;
        var lightText = lights != null && lights.TryGet(face, out var lv) ? $" · light {lv.Sky}/{lv.Block}" : "";
        return $"{name} @ ({loc.X}, {loc.Y}, {loc.Z}) face ({hit.Value.Normal.X}, {hit.Value.Normal.Y}, {hit.Value.Normal.Z}){lightText}";
    }

    private List<object[]> BuildSlotRows(ItemSlot[]? slots, int count, int selectedIdx)
    {
        List<object[]> rows = [];

        for (var i = 0; i < count; i++)
        {
            var s = Slots.Read(slots, i);
            rows.Add([i, s == default ? "(empty)" : lookup.FormatEntName(s.Item), s.Count, s.Damage, i == selectedIdx ? "★" : ""]);
        }

        return rows;
    }

    private List<object[]> BuildSlotRowsNoSelect(ItemSlot[]? slots, int count)
    {
        List<object[]> rows = [];

        for (var i = 0; i < count; i++)
        {
            var s = Slots.Read(slots, i);
            rows.Add([i, s == default ? "(empty)" : lookup.FormatEntName(s.Item), s.Count, s.Damage]);
        }

        return rows;
    }

    private List<object[]> BuildNonEmptySlotRows(ItemSlot[]? slots, int count)
    {
        List<object[]> rows = [];

        for (var i = 0; i < count; i++)
        {
            var s = Slots.Read(slots, i);

            if (s != default && s.Count > 0)
                rows.Add([i, lookup.FormatEntName(s.Item), s.Count, s.Damage]);
        }

        return rows;
    }

    private void CountChunkDetails(
        DimensionChunkBag? chunks,
        out int ready,
        out int lit,
        out int rendered,
        out int queued,
        out long quads)
    {
        ready = 0;
        lit = 0;
        rendered = 0;
        queued = 0;
        quads = 0;

        if (chunks == null)
            return;

        foreach (var chunk in chunks.Ents)
        {
            if (chunk.HasIsReadyToRender && chunk.IsReadyToRender)
                ready++;

            if (chunk.HasIsLightReady && chunk.IsLightReady)
                lit++;

            if (chunk.HasUnrendered)
                queued += BitOperations.PopCount(chunk.Unrendered);

            if (!chunk.HasRendered)
                continue;

            var mask = chunk.Rendered;
            rendered += BitOperations.PopCount(mask);

            if (mask == 0 || !chunk.HasSections || chunk.Sections.IsEmpty)
                continue;

            var sections = chunk.Sections.Span;

            while (mask != 0)
            {
                var y = BitOperations.TrailingZeroCount(mask);
                mask &= mask - 1;

                if (y < sections.Length)
                {
                    var sec = sections[y];

                    if (sec.HasTerrainMesh)
                        quads += sec.TerrainMesh.Count / 4;
                }
            }
        }
    }

    private int CountDroppedItems(DimensionRigidBag? rigids)
    {
        if (rigids == null)
            return 0;

        var count = 0;

        foreach (var rigid in rigids.Ents)
        {
            if (rigid.HasDroppedItem && rigid.DroppedItem != default)
                count++;
        }

        return count;
    }

    private string FormatVec3(Vec3 v) =>
        string.Create(CultureInfo.InvariantCulture, $"({v.X:0.###}, {v.Y:0.###}, {v.Z:0.###})");
}
