namespace Craftdig;

[Dimension]
public class DimensionAetherTerrainGenerator(ModuleNative blocks, WorldTerrainNoise noise, DimensionTerrainLanding landing)
    : ITerrainGenerator
{
    private const int Bottom = 32;
    private const int Top = 96;

    public void Generate(ChunkBlocks chunk, Vec2i cloc)
    {
        var origin = cloc * SectionSize;
        Ent limestone = blocks.CloudLimestoneBlock;
        Ent air = blocks.AirBlock;
        chunk.Fill(air);
        Span<float> samples = stackalloc float[SectionVolume];
        Span<long> distances = stackalloc long[SectionSize * SectionSize];

        for (int i = 0; i < distances.Length; i++)
            distances[i] = landing.DistanceTo(origin + (i % SectionSize, i / SectionSize));

        for (int baseZ = Bottom; baseZ < Top; baseZ += SectionSize)
        {
            var sectionOrigin = new Vec3i(origin, baseZ);
            noise.SampleSection(sectionOrigin, samples);
            var section = chunk.Slice(baseZ / SectionSize);

            for (int i = 0; i < section.Length; i++)
            {
                int height = baseZ + i / distances.Length - landing.Floor.Z;
                section[i] = IsIsland(height, samples[i], distances[i % distances.Length]) ? limestone : air;
            }

            landing.Place(section, sectionOrigin, limestone);
        }
    }

    private bool IsIsland(int height, float sample, long distance)
    {
        float thickness = 2 + sample * 24;

        // Support the arrival island even when the surrounding noise would leave open sky.
        if (distance < 32)
            thickness = Math.Max(thickness, 12 - distance * 0.46f + sample * 4);

        return height <= Math.Max(0, distance - 5) && Math.Abs(height + 4) < thickness;
    }
}
