namespace Craftdig;

[Dimension]
public class DimensionNetherTerrainGenerator(ModuleNative blocks, WorldTerrainNoise noise, DimensionTerrainLanding landing)
    : ITerrainGenerator
{
    private const int Bottom = 32;
    private const int Top = 96;

    public void Generate(ChunkBlocks chunk, Vec2i cloc)
    {
        var origin = cloc * SectionSize;
        Ent scoria = blocks.ScoriaBlock;
        Ent air = blocks.AirBlock;
        chunk.Fill(scoria);
        Span<float> samples = stackalloc float[SectionVolume];

        for (int baseZ = Bottom; baseZ < Top; baseZ += SectionSize)
        {
            var sectionOrigin = new Vec3i(origin, baseZ);
            noise.SampleSection(sectionOrigin, samples);
            var section = chunk.Slice(baseZ / SectionSize);

            for (int i = 0; i < section.Length; i++)
            {
                int z = baseZ + i / (SectionSize * SectionSize);
                float halfHeight = Math.Max(2, 14 + samples[i] * 24);
                section[i] = Math.Abs(z - landing.Floor.Z - 1) > halfHeight ? scoria : air;
            }

            landing.Place(section, sectionOrigin, scoria);
        }
    }
}
