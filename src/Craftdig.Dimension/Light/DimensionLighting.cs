namespace Craftdig;

[Dimension]
public class DimensionLighting(
    DimensionEnt dimension,
    DimensionBlocksRaw blocks,
    DimensionLightsRaw lights,
    DimensionLightChanges lightChanges,
    DimensionLightPropagation propagation,
    DimensionSkyLightHeight skyLightHeight,
    DimensionLightBorders borders)
{
    private readonly LightQueues queues = new()
    {
        Pending = new(),
        SkyIncrease = new(SectionVolume),
        SkyDecrease = new(SectionVolume),
        BlockIncrease = new(SectionVolume),
        BlockDecrease = new(SectionVolume),
        ClearedSources = [],
    };

    public void ConnectChunk(Vec2i cloc)
    {
        borders.Seed(cloc, queues.BlockIncrease, queues.SkyIncrease);
        RunIncrease(LightChannel.Block, cloc);
        RunIncrease(LightChannel.Sky, cloc);
    }

    public void BlockChanged(Vec3i loc, Ent previous, Ent current)
    {
        if (previous.LightEmission != current.LightEmission || previous.LightOpacity != current.LightOpacity)
            queues.Pending.Add(loc, previous);
    }

    public void Tick()
    {
        foreach (var change in queues.Pending.Span)
            ProcessBlockChange(change.Loc, change.Prev);

        queues.Pending.Clear();
        RunDecrease(LightChannel.Block);
        RunDecrease(LightChannel.Sky);
        RunIncrease(LightChannel.Block);
        RunIncrease(LightChannel.Sky);
    }

    private void ProcessBlockChange(Vec3i loc, Ent previous)
    {
        if (!blocks.TryGet(loc, out var current) || !lights.TryGetChunkLight(loc.Xy.ToCloc(), out var chunkLight))
            return;

        byte oldBlock = chunkLight.Block(loc);
        byte oldSky = chunkLight.Sky(loc);

        if (previous.LightEmission != current.LightEmission || previous.LightOpacity != current.LightOpacity)
            BeginDecrease(LightChannel.Block, loc, oldBlock);

        if (!dimension.HasSkyLight || previous.LightOpacity == current.LightOpacity)
            return;

        int column = ((loc.Y & SectionMask) << SectionBits) | (loc.X & SectionMask);
        int oldHeight = chunkLight.SkyHeight[column];
        int newHeight = FindSkyHeight(loc.X, loc.Y);
        chunkLight.SkyHeight[column] = (ushort)newHeight;

        if (newHeight > oldHeight)
        {
            for (int z = oldHeight; z < newHeight; z++)
            {
                var changed = new Vec3i(loc.X, loc.Y, z);
                lightChanges.Add(changed);
                BeginDecrease(LightChannel.Sky, changed, LightLevel.Max);
            }
        }
        else if (newHeight < oldHeight)
        {
            for (int z = newHeight; z < oldHeight; z++)
            {
                var changed = new Vec3i(loc.X, loc.Y, z);
                lightChanges.Add(changed);
                QueueIncrease(LightChannel.Sky, changed, LightLevel.Max);
            }
        }
        else BeginDecrease(LightChannel.Sky, loc, oldSky);

        QueueNeighbors(LightChannel.Sky, loc);
    }

    private int FindSkyHeight(int x, int y)
    {
        var cloc = new Vec2i(x, y).ToCloc();

        if (!blocks.TryGetChunkBlocks(cloc, out var chunkBlocks))
            return 0;

        return skyLightHeight.Find(chunkBlocks, x, y);
    }

    private void BeginDecrease(LightChannel channel, Vec3i loc, byte oldLevel)
    {
        if (oldLevel == 0)
        {
            SeedBaseline(channel, loc);
            QueueNeighbors(channel, loc);
            return;
        }

        ForceClear(channel, loc);
        DecreaseQueue(channel).Enqueue(new(loc, oldLevel));
    }

    private void RunDecrease(LightChannel channel)
    {
        var queue = DecreaseQueue(channel);
        var cleared = queues.ClearedSources;

        while (queue.TryDequeue(out var node))
        {
            cleared.Add(node.Loc);

            for (int i = 0; i < DimensionLightPropagation.DirectionCount; i++)
            {
                var neighbor = node.Loc + propagation.Direction(i);

                if (!TryGetLevel(channel, neighbor, out byte neighborLevel) || neighborLevel == 0)
                    continue;

                byte contribution = Contribution(channel, node.Level, node.Loc, neighbor);

                if (contribution != 0 && neighborLevel <= contribution)
                {
                    if (ForceClear(channel, neighbor))
                        queue.Enqueue(new(neighbor, neighborLevel));
                    else QueueIncrease(channel, neighbor, neighborLevel);
                }
                else QueueIncrease(channel, neighbor, neighborLevel);
            }
        }

        foreach (var loc in cleared)
            SeedBaseline(channel, loc);

        cleared.Clear();
    }

    private void RunIncrease(LightChannel channel) => RunIncrease(channel, null);

    private void RunIncrease(LightChannel channel, Vec2i? untrackedCloc)
    {
        var queue = IncreaseQueue(channel);

        while (queue.TryDequeue(out var loc))
        {
            // A decrease elsewhere in the same batch may have extinguished this source.
            if (!TryGetLevel(channel, loc, out byte level) || level == 0)
                continue;

            for (int i = 0; i < DimensionLightPropagation.DirectionCount; i++)
            {
                var neighbor = loc + propagation.Direction(i);

                if (!TryGetLevel(channel, neighbor, out byte neighborLevel))
                    continue;

                byte contribution = Contribution(channel, level, loc, neighbor);

                if (contribution <= neighborLevel)
                    continue;

                if (SetLevel(channel, neighbor, contribution, untrackedCloc))
                    queue.Enqueue(neighbor);
            }
        }
    }

    private byte Contribution(LightChannel channel, byte source, Vec3i from, Vec3i to)
    {
        if (source == 0 || !blocks.TryGet(to, out var block))
            return 0;

        return propagation.Contribution(channel, source, block.LightOpacity, from.Z, to.Z);
    }

    private void QueueNeighbors(LightChannel channel, Vec3i loc)
    {
        for (int i = 0; i < DimensionLightPropagation.DirectionCount; i++)
        {
            var neighbor = loc + propagation.Direction(i);

            if (TryGetLevel(channel, neighbor, out byte level))
                QueueIncrease(channel, neighbor, level);
        }

        SeedBaseline(channel, loc);
    }

    private void SeedBaseline(LightChannel channel, Vec3i loc)
    {
        if (channel == LightChannel.Sky)
        {
            if (lights.TryGetChunkLight(loc.Xy.ToCloc(), out var light) && light.IsDirectSky(loc))
                QueueIncrease(channel, loc, LightLevel.Max);

            return;
        }

        if (blocks.TryGet(loc, out var block) && block.LightEmission != 0)
        {
            SetLevel(channel, loc, block.LightEmission);
            QueueIncrease(channel, loc, block.LightEmission);
        }
    }

    private void QueueIncrease(LightChannel channel, Vec3i loc, byte level)
    {
        if (level != 0)
            IncreaseQueue(channel).Enqueue(loc);
    }

    private bool TryGetLevel(LightChannel channel, Vec3i loc, out byte value)
    {
        if ((uint)loc.Z >= HeightSize || !lights.TryGetChunkLight(loc.Xy.ToCloc(), out var light))
        {
            value = 0;
            return false;
        }

        value = channel == LightChannel.Sky ? light.Sky(loc) : light.Block(loc);
        return true;
    }

    private bool SetLevel(LightChannel channel, Vec3i loc, byte value) => SetLevel(channel, loc, value, null);

    private bool SetLevel(LightChannel channel, Vec3i loc, byte value, Vec2i? untrackedCloc)
    {
        if ((uint)loc.Z >= HeightSize || !lights.TryGetChunkLight(loc.Xy.ToCloc(), out var light))
            return false;

        if (channel == LightChannel.Sky && light.IsDirectSky(loc))
            return false;

        if (!light.SetStored(channel, loc, value))
            return false;

        if (loc.Xy.ToCloc() != untrackedCloc)
            lightChanges.Add(loc);

        return true;
    }

    private bool ForceClear(LightChannel channel, Vec3i loc)
    {
        if ((uint)loc.Z >= HeightSize || !lights.TryGetChunkLight(loc.Xy.ToCloc(), out var light))
            return false;

        if (channel == LightChannel.Sky && light.IsDirectSky(loc))
            return false;

        if (light.SetStored(channel, loc, 0))
        {
            lightChanges.Add(loc);
            return true;
        }

        return false;
    }

    private Queue<Vec3i> IncreaseQueue(LightChannel channel) =>
        channel == LightChannel.Sky ? queues.SkyIncrease : queues.BlockIncrease;

    private Queue<LightNode> DecreaseQueue(LightChannel channel) =>
        channel == LightChannel.Sky ? queues.SkyDecrease : queues.BlockDecrease;

    private struct LightQueues
    {
        public ValueChanges<Ent> Pending;
        public Queue<Vec3i> SkyIncrease;
        public Queue<LightNode> SkyDecrease;
        public Queue<Vec3i> BlockIncrease;
        public Queue<LightNode> BlockDecrease;
        public List<Vec3i> ClearedSources;
    }
}
