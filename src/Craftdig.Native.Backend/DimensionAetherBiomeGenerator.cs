namespace Craftdig;

[Dimension]
public class DimensionAetherBiomeGenerator(FnGraph graph, ModuleNative blocks, WorldMeta world, DimensionTerrainLanding landing)
    : IBiomeGenerator
{
    private const int TreeCellSize = 8;
    private readonly FnGraphNode scatter = graph.Create(FnNodeType.White);

    public void Generate(ChunkBlocks chunk, Vec2i cloc)
    {
        Span<int> surface = stackalloc int[SectionSize * SectionSize];

        for (int y = 0; y < SectionSize; y++)
        {
            for (int x = 0; x < SectionSize; x++)
            {
                int z = FindSurface(chunk, x, y);
                surface[y * SectionSize + x] = z;

                if (z >= 0)
                    chunk[(x, y, z)] = blocks.CloudgrassBlock;
            }
        }

        var origin = cloc * SectionSize;

        // Each cell contains its whole crown, so neighboring chunks can generate independently.
        for (int y = 0; y < SectionSize; y += TreeCellSize)
        {
            for (int x = 0; x < SectionSize; x += TreeCellSize)
            {
                var cell = origin + (x, y);

                if (scatter.GenSingle2D(cell, world.Seed) < 0.12f)
                    continue;

                var trunk = new Vec2i(x + 2 + Jitter(cell + (1, 0)), y + 2 + Jitter(cell + (0, 1)));
                int ground = surface[trunk.Y * SectionSize + trunk.X];

                if (ground < 0 || landing.DistanceTo(origin + trunk) <= 3)
                    continue;

                GrowTree(chunk, new(trunk, ground), 4 + Jitter(cell + (1, 1)));
            }
        }
    }

    private int FindSurface(ChunkBlocks chunk, int x, int y)
    {
        for (int sz = SectionHeight - 1; sz >= 0; sz--)
        {
            var section = chunk.ReadSection(sz, out var uniform);

            if (section.IsEmpty)
            {
                if (uniform.IsSolid)
                    return (sz + 1) * SectionSize - 1;

                continue;
            }

            for (int z = SectionSize - 1; z >= 0; z--)
            {
                if (section[new Vec3i(x, y, z).ToInnerIndex()].IsSolid)
                    return sz * SectionSize + z;
            }
        }

        return -1;
    }

    private int Jitter(Vec2i cell) => Math.Clamp((int)((scatter.GenSingle2D(cell, world.Seed) + 1) * 2), 0, 3);

    private void GrowTree(ChunkBlocks chunk, Vec3i ground, int height)
    {
        int crown = ground.Z + height;

        if (crown + 1 >= HeightSize)
            return;

        for (int z = ground.Z + 1; z <= crown; z++)
            chunk[new(ground.Xy, z)] = blocks.SilverwoodBlock;

        for (int z = crown - 2; z <= crown + 1; z++)
        {
            int radius = z == crown + 1 ? 1 : 2;

            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    if (Math.Abs(dx) + Math.Abs(dy) > radius + 1)
                        continue;

                    var loc = new Vec3i(ground.X + dx, ground.Y + dy, z);

                    if (chunk[loc] == blocks.AirBlock)
                        chunk[loc] = blocks.SunLeavesBlock;
                }
            }
        }
    }
}
