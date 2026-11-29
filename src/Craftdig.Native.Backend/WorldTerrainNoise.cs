namespace Craftdig;

[World]
public class WorldTerrainNoise
{
    private readonly float[] sampleX = new float[SectionVolume];
    private readonly float[] sampleY = new float[SectionVolume];
    private readonly float[] sampleZ = new float[SectionVolume];
    private readonly FnGraphNode noise;
    private readonly int seed;

    public WorldTerrainNoise(FnGraph graph, WorldMeta world)
    {
        seed = world.Seed;

        for (int i = 0; i < SectionVolume; i++)
        {
            var offset = Rotate(new Vec3(i % SectionSize, i / SectionSize % SectionSize, i / (SectionSize * SectionSize)));
            sampleX[i] = offset.X;
            sampleY[i] = offset.Y;
            sampleZ[i] = offset.Z;
        }

        const float gain = 0.5f;
        const float amplitude = 1f / (1f + gain + gain * gain);
        var simplex = graph.Create(FnNodeType.Simplex)
            .Float(FnFloatVariable.FeatureScale, 100)
            .Float(FnFloatVariable.OutputMinimum, -amplitude)
            .Float(FnFloatVariable.OutputMaximum, amplitude);
        noise = graph.Create(FnNodeType.FractalFbm)
            .Integer(FnIntegerVariable.Octaves, 3)
            .Float(FnFloatVariable.Lacunarity, 2)
            .Hybrid(FnHybrid.Gain, gain)
            .Hybrid(FnHybrid.WeightedStrength, 0)
            .Source(FnSource.Source, simplex);
    }

    public void SampleSection(Vec3i origin, Span<float> samples) =>
        noise.GenPositionArray3D(samples[..SectionVolume], sampleX, sampleY, sampleZ, Rotate(origin), seed);

    private Vec3 Rotate(Vec3 point) => new Vec3((point.X + point.Y + point.Z) * (2f / 3f)) - point;
}
