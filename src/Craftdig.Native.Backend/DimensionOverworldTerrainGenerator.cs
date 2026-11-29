namespace Craftdig;

[Dimension]
public class DimensionOverworldTerrainGenerator(ModuleNative blocks, WorldTerrainNoise noise) : ITerrainGenerator
{
    private const int Center = 60;
    private const int Scale = 30;
    private const int StoneTop = Center - Scale / 2;
    private const int AirBottom = Center + Scale * 3 / 2;

    public void Generate(ChunkBlocks chunk, Vec2i cloc)
    {
        var origin = cloc * SectionSize;
        Ent stone = blocks.StoneBlock;
        Ent air = blocks.AirBlock;
        Span<float> samples = stackalloc float[SectionVolume];

        for (int sz = 0; sz < SectionHeight; sz++)
        {
            int baseZ = sz * SectionSize;

            if (baseZ + SectionSize < StoneTop || baseZ > AirBottom)
            {
                chunk.Fill(sz, baseZ > AirBottom ? air : stone);
                continue;
            }

            noise.SampleSection(new(origin, baseZ), samples);
            var section = chunk.Slice(sz);

            for (int i = 0; i < section.Length; i++)
            {
                int z = baseZ + i / (SectionSize * SectionSize);
                float bias = (z - Center) / (float)Scale;
                bool solid = z <= StoneTop || (z < AirBottom && samples[i] + 0.5f >= bias);
                section[i] = solid ? stone : air;
            }

            // The origin column runs through every sampled section.
            if (origin == Vec2i.Zero)
            {
                for (int z = 0; z < SectionSize; z++)
                    section[z * SectionSize * SectionSize] = stone;
            }
        }
    }
}
