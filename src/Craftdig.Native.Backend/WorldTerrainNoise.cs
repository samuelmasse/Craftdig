namespace Craftdig;

[World]
public class WorldTerrainNoise(FnGraph graph, WorldMeta world)
{
    private const float Gain = 0.5f;
    private const float Amplitude = 1f / (1f + Gain + Gain * Gain);

    private readonly FnGraphNode noise = graph.Create(FnNodeType.DomainRotatePlane)
        .RotationType(FnRotationType.ImproveXyPlanes)
        .Source(FnSource.Source, graph.Create(FnNodeType.FractalFbm)
            .Integer(FnIntegerVariable.Octaves, 3)
            .Float(FnFloatVariable.Lacunarity, 2)
            .Hybrid(FnHybrid.Gain, Gain)
            .Hybrid(FnHybrid.WeightedStrength, 0)
            .Source(FnSource.Source, graph.Create(FnNodeType.Simplex)
                .Float(FnFloatVariable.FeatureScale, 100)
                .Float(FnFloatVariable.OutputMinimum, -Amplitude)
                .Float(FnFloatVariable.OutputMaximum, Amplitude)));

    public void SampleSection(Vec3i origin, Span<float> samples) =>
        noise.GenUniformGrid3D(samples[..SectionVolume], origin, new(SectionSize), Vec3.One, world.Seed);
}
