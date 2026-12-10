namespace Craftdig;

/// <summary>Exposes Craftdig world, chunk, section, SVB, and player timing metrics inside <c>GET /api/perf</c>.</summary>
public class CraftdigBridgePerfProvider(CraftdigBridgeLookup lookup) : IBridgePerfProvider
{
    public void CollectExtra(Dictionary<string, object?> extra)
    {
        var app = lookup.FindActiveScope<AppScope>();
        var renderDistance = app != null ? lookup.FindService<AppRenderDistance>(app) : null;

        if (renderDistance != null)
            extra["renderDistance"] = renderDistance.Far;

        var root = lookup.FindActiveScope<RootScope>();
        var gl = root != null ? lookup.FindService<RootGl>(root) : null;

        if (gl != null)
            extra["glBufferBytes"] = gl.BufferUsage;

        var world = lookup.FindActiveScope<WorldScope>();

        if (world != null)
            CollectWorldMetrics(world, extra);

        var playerScope = lookup.FindActiveScope<PlayerScope>();
        var dimension = playerScope != null
            ? lookup.FindAncestorScope<DimensionScope>(playerScope)
            : lookup.FindActiveScope<DimensionScope>();

        if (dimension != null)
            CollectDimensionMetrics(dimension, extra);

        if (playerScope != null)
            CollectPlayerMetrics(playerScope, extra);
    }

    private void CollectWorldMetrics(WorldScope world, Dictionary<string, object?> extra)
    {
        var instances = world.SnapshotInstances();
        var clock = lookup.FindService<WorldClock>(instances);
        var sky = lookup.FindService<WorldSky>(instances);
        var tick = lookup.FindService<WorldTick>(instances);

        if (clock != null)
        {
            extra["worldTime"] = clock.Time;
            extra["worldClock"] = lookup.FormatWorldTime(clock.Time, clock.DayTicks);
        }

        if (sky != null)
            extra["skyStrength"] = Math.Round(sky.Strength, 3);

        if (tick != null)
            extra["tickSpeed"] = Math.Round(tick.Speed, 3);
    }

    private void CollectDimensionMetrics(DimensionScope dimension, Dictionary<string, object?> extra)
    {
        var instances = dimension.SnapshotInstances();
        var def = lookup.FindService<DimensionEnt>(instances);
        var chunkBag = lookup.FindService<DimensionChunkBag>(instances);
        var pending = lookup.FindService<DimensionChunkPending>(instances);
        var entArena = lookup.FindService<DimensionEntArena>(instances);
        var rigidBag = lookup.FindService<DimensionRigidBag>(instances);
        var particles = lookup.FindService<DimensionBlockParticleBag>(instances);
        var stations = lookup.FindService<DimensionStationIndex>(instances);
        var svb = lookup.FindService<DimensionSharedVertexBuffer>(instances);

        if (def != null)
            extra["dimension"] = lookup.FormatEntName(def);

        if (chunkBag != null)
        {
            CountChunks(chunkBag, out var ready, out var renderedSections, out var queuedSections);
            extra["loadedChunks"] = chunkBag.Count;
            extra["readyChunks"] = ready;
            extra["renderedSections"] = renderedSections;
            extra["queuedSections"] = queuedSections;
        }

        if (pending != null)
            extra["pendingChunks"] = pending.Count;

        if (entArena != null)
            extra["dimensionEnts"] = entArena.Allocated;

        if (rigidBag != null)
            extra["rigidEnts"] = rigidBag.Count;

        if (stations != null)
            extra["stations"] = stations.All.Count;

        if (particles != null)
            extra["blockParticles"] = particles.Count;

        if (svb != null)
        {
            extra["svbUsedBytes"] = svb.Allocator.Used;
            extra["svbSizeBytes"] = svb.Size;
            extra["svbAllocations"] = svb.Allocator.Allocations.Length;
        }
    }

    private void CollectPlayerMetrics(PlayerScope playerScope, Dictionary<string, object?> extra)
    {
        var instances = playerScope.SnapshotInstances();
        var metrics = lookup.FindService<PlayerMetrics>(instances);
        var player = lookup.FindService<PlayerEnt>(instances);

        if (metrics != null)
        {
            extra["tps"] = metrics.TickMetricWindow.Value.Ticks;
            extra["tickMaxMs"] = Math.Round(metrics.TickMetric.Value.Max, 3);
            extra["renderMaxMs"] = Math.Round(metrics.RenderMetric.Value.Max, 3);
        }

        if (player != null && player.IsAlive && player.HasPosition)
        {
            var cloc = player.Position.ToLoc().Xy.ToCloc();
            extra["playerPos"] = lookup.FormatVec3d(player.Position);
            extra["playerChunk"] = $"({cloc.X}, {cloc.Y})";
        }
    }

    private void CountChunks(DimensionChunkBag chunkBag, out int ready, out int rendered, out int queued)
    {
        ready = 0;
        rendered = 0;
        queued = 0;

        foreach (var chunk in chunkBag.Ents)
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
