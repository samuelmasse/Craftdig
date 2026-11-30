namespace Craftdig;

[Dimension]
public class DimensionNetherBiomeGenerator(FnGraph graph, ModuleNative blocks, WorldMeta world, DimensionTerrainLanding landing)
    : IBiomeGenerator
{
    private readonly FnGraphNode geology = graph.Create(FnNodeType.Simplex)
        .Float(FnFloatVariable.FeatureScale, 22)
        .Integer(FnIntegerVariable.SeedOffset, 1);
    private readonly FnGraphNode pillars = graph.Create(FnNodeType.Simplex)
        .Float(FnFloatVariable.FeatureScale, 8)
        .Integer(FnIntegerVariable.SeedOffset, 2);

    public void Generate(ChunkBlocks chunk, Vec2i cloc)
    {
        const int pairs = SectionSize / 2;
        var origin = cloc * SectionSize;
        Span<float> rock = stackalloc float[SectionSize * SectionSize];
        Span<float> relief = stackalloc float[pairs * pairs];
        geology.GenUniformGrid2D(rock, origin, (SectionSize, SectionSize), (1, 1), world.Seed);
        pillars.GenUniformGrid2D(relief, origin, (pairs, pairs), (2, 2), world.Seed);

        for (int y = 0; y < SectionSize; y++)
        {
            for (int x = 0; x < SectionSize; x++)
            {
                var column = new Vec2i(x, y);
                float band = rock[y * SectionSize + x];
                float peak = relief[(y / 2) * pairs + x / 2];
                DecorateColumn(chunk, column, origin + column, band, peak);
            }
        }
    }

    private void DecorateColumn(ChunkBlocks chunk, Vec2i column, Vec2i worldColumn, float band, float peak)
    {
        int middle = landing.Floor.Z + 1;

        if ((uint)middle >= HeightSize || chunk[new(column, middle)].IsSolid)
            return;

        int floor = middle - 1;
        int roof = middle + 1;

        while (floor >= 0 && !chunk[new(column, floor)].IsSolid)
            floor--;

        while (roof < HeightSize && !chunk[new(column, roof)].IsSolid)
            roof++;

        if (floor < 0 || roof == HeightSize)
            return;

        if (band > 0.16f)
        {
            int height = Math.Clamp((int)((peak + 0.25f) * 12), 0, Math.Max(0, roof - floor - 2));

            if (landing.Contains(worldColumn))
                height = 0;

            for (int z = Math.Max(0, floor - 2); z <= floor + height; z++)
                chunk[new(column, z)] = blocks.BasaltBlock;

            if (peak is > -0.12f and < 0.08f)
                chunk[new(column, floor + height)] = blocks.EmberstoneBlock;
        }
        else if (band > -0.04f)
            chunk[new(column, floor)] = blocks.EmberstoneBlock;

        if (band < -0.48f && peak > 0.12f)
            chunk[new(column, roof)] = blocks.GlowstoneBlock;
    }
}
