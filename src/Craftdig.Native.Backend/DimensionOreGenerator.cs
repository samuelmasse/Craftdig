namespace Craftdig;

[Dimension]
public class DimensionOreGenerator(
    FnGraph graph,
    ModuleNative blocks,
    ModuleMining mining,
    WorldMeta world,
    DimensionEnt dimension)
{
    private readonly FnGraphNode scatter = graph.Create(FnNodeType.White)
        .Float(FnFloatVariable.OutputMinimum, 0)
        .Float(FnFloatVariable.OutputMaximum, 1);
    private readonly OreDeposit[] ores = mining.ForDimension(dimension);

    public void Generate(ChunkBlocks chunk, Vec2i cloc)
    {
        var origin = cloc * SectionSize;

        for (int i = 0; i < ores.Length; i++)
        {
            // Include neighboring centers so a vein continues across a chunk edge in either generation order.
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                    PlaceDeposits(chunk, origin, cloc + (dx, dy), ores[i], i);
            }
        }
    }

    private void PlaceDeposits(ChunkBlocks chunk, Vec2i origin, Vec2i source, OreDeposit ore, int band)
    {
        const int channels = 5;
        int n = ore.Attempts;
        Span<float> samples = stackalloc float[n * channels];
        scatter.GenUniformGrid3D(samples, new(source.X * n, source.Y, band * channels), new(n, 1, channels), Vec3.One, world.Seed);
        var local = source * SectionSize - origin;

        for (int i = 0; i < n; i++)
        {
            var center = new Vec3(local.X + samples[i] * SectionSize, local.Y + samples[n + i] * SectionSize,
                samples[2 * n + i] * ore.Ceiling);
            float radius = ore.Radius * (0.8f + samples[3 * n + i] * 0.4f);
            float reach = 2 * radius;

            if (center.X + reach < 0 || center.Y + reach < 0 || center.X - reach >= SectionSize || center.Y - reach >= SectionSize)
                continue;

            var (sin, cos) = MathF.SinCos(samples[4 * n + i] * MathF.PI);
            PlaceVein(chunk, ore, center, radius, reach, sin, cos);
        }
    }

    private void PlaceVein(ChunkBlocks chunk, OreDeposit ore, Vec3 center, float radius, float reach, float sin, float cos)
    {
        int lowZ = Math.Max(1, (int)MathF.Floor(center.Z - radius));
        int highZ = Math.Min(ore.Ceiling - 1, (int)(center.Z + radius));
        int lowX = Math.Max(0, (int)MathF.Floor(center.X - reach));
        int highX = Math.Min(SectionMask, (int)(center.X + reach));
        int lowY = Math.Max(0, (int)MathF.Floor(center.Y - reach));
        int highY = Math.Min(SectionMask, (int)(center.Y + reach));

        for (int y = lowY; y <= highY; y++)
        {
            for (int x = lowX; x <= highX; x++)
            {
                float dx = x + 0.5f - center.X;
                float dy = y + 0.5f - center.Y;
                float along = (dx * cos + dy * sin) * 0.5f;
                float across = dy * cos - dx * sin;
                float remaining = radius * radius - along * along - across * across;

                if (remaining < 0)
                    continue;

                for (int z = lowZ; z <= highZ; z++)
                {
                    float dz = z + 0.5f - center.Z;
                    var loc = new Vec3i(x, y, z);

                    if (dz * dz <= remaining && chunk[loc] == blocks.StoneBlock)
                        chunk[loc] = ore.Block;
                }
            }
        }
    }
}
