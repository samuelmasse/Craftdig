namespace Craftdig;

[Dimension]
public class DimensionOverworldTerrainGenerator(FnGraph graph, ModuleNative blocks, WorldMeta world, WorldTerrainNoise noise)
    : ITerrainGenerator
{
    private const int Center = 60;
    private const int Scale = 30;
    private const int StoneTop = Center - Scale / 2;
    private const int AirBottom = Center + Scale * 3 / 2;

    private readonly FnGraphNode bedrock = graph.Create(FnNodeType.White)
        .Integer(FnIntegerVariable.SeedOffset, 11)
        .Float(FnFloatVariable.OutputMinimum, 0)
        .Float(FnFloatVariable.OutputMaximum, 1);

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
                bool solid = z <= StoneTop || z < AirBottom && samples[i] + 0.5f >= bias;
                section[i] = solid ? stone : air;
            }
        }

        PlaceBedrock(chunk, origin);
    }

    private void PlaceBedrock(ChunkBlocks chunk, Vec2i origin)
    {
        const int layer = SectionSize * SectionSize;
        var section = chunk.Slice(0);
        Ent block = blocks.BedrockBlock;
        section[..layer].Fill(block);
        Span<float> samples = stackalloc float[4 * layer];
        bedrock.GenUniformGrid3D(samples, new(origin, 1), new(SectionSize, SectionSize, 4), Vec3.One, world.Seed);

        // The floor is continuous. Each of the four layers above it contains progressively less bedrock.
        for (int i = 0; i < samples.Length; i++)
        {
            if (samples[i] < (4 - i / layer) * 0.2f)
                section[layer + i] = block;
        }
    }
}
