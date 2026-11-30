namespace Craftdig;

[Dimension]
public class DimensionCaveGenerator(FnGraph graph, ModuleNative blocks, WorldMeta world, DimensionTerrainLanding landing)
{
    private const float TunnelWidth = 0.20f;

    // Leave cover over most shallow tunnels. In entrance regions a passage can reach daylight at walking width.
    private readonly FnGraphNode entrances = graph.Create(FnNodeType.Remap)
        .Source(FnSource.Source, graph.Create(FnNodeType.Simplex)
            .Float(FnFloatVariable.FeatureScale, 96)
            .Integer(FnIntegerVariable.SeedOffset, 41))
        .Hybrid(FnHybrid.FromMinimum, -2f / 21f)
        .Hybrid(FnHybrid.FromMaximum, 10f / 21f)
        .Hybrid(FnHybrid.ToMinimum, -0.07f)
        .Hybrid(FnHybrid.ToMaximum, 0.17f)
        .ClampOutput(true);

    // Where two zero surfaces meet they form a tunnel. A third surface forks the passage at intersections.
    private readonly FnGraphNode tunnels = graph.Create(FnNodeType.Add)
        .Source(FnSource.Lhs, graph.Create(FnNodeType.PowInt)
            .Source(FnSource.Value, graph.Create(FnNodeType.Simplex)
                .Float(FnFloatVariable.FeatureScale, 72)
                .Integer(FnIntegerVariable.SeedOffset, 17))
            .Integer(FnIntegerVariable.Power, 2))
        .Hybrid(FnHybrid.Rhs, graph.Create(FnNodeType.Min)
            .Source(FnSource.Lhs, graph.Create(FnNodeType.PowInt)
                .Source(FnSource.Value, graph.Create(FnNodeType.Simplex)
                    .Float(FnFloatVariable.FeatureScale, 58)
                    .Integer(FnIntegerVariable.SeedOffset, 23))
                .Integer(FnIntegerVariable.Power, 2))
            .Hybrid(FnHybrid.Rhs, graph.Create(FnNodeType.PowInt)
                .Source(FnSource.Value, graph.Create(FnNodeType.Simplex)
                    .Float(FnFloatVariable.FeatureScale, 87)
                    .Integer(FnIntegerVariable.SeedOffset, 37))
                .Integer(FnIntegerVariable.Power, 2)));

    public void Carve(ChunkBlocks chunk, Vec2i cloc, Span<int> surface, int topSection)
    {
        var origin = cloc * SectionSize;
        Span<float> surfaceWidths = stackalloc float[SectionSize * SectionSize];
        entrances.GenUniformGrid2D(surfaceWidths, origin, new(SectionSize), Vec2.One, world.Seed);
        Span<float> samples = stackalloc float[SectionVolume];

        for (int sz = 0; sz <= topSection; sz++)
        {
            int baseZ = sz * SectionSize;

            // Compress the vertical scale so passages tend to run along a slope a player can follow.
            tunnels.GenUniformGrid3D(samples, new(origin, baseZ * 1.5f), new(SectionSize), new(1, 1, 1.5f), world.Seed);
            CarveSection(chunk, new(origin, baseZ), surface, surfaceWidths, samples);
        }
    }

    private void CarveSection(ChunkBlocks chunk, Vec3i origin, Span<int> surface, ReadOnlySpan<float> surfaceWidths,
        ReadOnlySpan<float> samples)
    {
        const int layer = SectionSize * SectionSize;
        Ent air = blocks.AirBlock;
        Ent bedrock = blocks.BedrockBlock;

        for (int i = 0; i < samples.Length; i++)
        {
            if (samples[i] >= TunnelWidth * TunnelWidth)
                continue;

            int column = i % layer;
            int z = origin.Z + i / layer;
            int depth = surface[column] - z;

            if (depth < 0 || z == 0)
                continue;

            float width = Math.Clamp(surfaceWidths[column] + depth * 0.015f, 0, TunnelWidth);
            var loc = new Vec3i(column % SectionSize, column / SectionSize, z);

            if (samples[i] >= width * width || depth < 4 && landing.Contains(origin.Xy + loc.Xy))
                continue;

            var block = chunk[loc];

            if (block == air || block == bedrock)
                continue;

            chunk[loc] = air;

            if (depth == 0)
                surface[column] = -1;
        }
    }
}
