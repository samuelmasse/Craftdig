namespace Craftdig;

[Dimension]
public class DimensionTreeGenerator(FnGraph graph, WorldMeta world, ModuleNative blocks, DimensionTerrainLanding landing)
{
    private const int TreeCellSize = 8;
    private readonly FnGraphNode scatter = graph.Create(FnNodeType.White);

    public void Generate(ChunkBlocks chunk, Vec2i cloc, ReadOnlySpan<int> surface, bool overworld)
    {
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

                bool birch = overworld && scatter.GenSingle2D(cell + (2, 1), world.Seed) > 0.35f;
                Ent log = overworld ? (birch ? blocks.BirchLogBlock : blocks.OakLogBlock) : blocks.SilverwoodBlock;
                Ent leaves = overworld ? (birch ? blocks.BirchLeavesBlock : blocks.OakLeavesBlock) : blocks.SunLeavesBlock;
                GrowTree(chunk, new(trunk, ground), 4 + Jitter(cell + (1, 1)), log, leaves);
            }
        }
    }

    private int Jitter(Vec2i cell) => Math.Clamp((int)((scatter.GenSingle2D(cell, world.Seed) + 1) * 2), 0, 3);

    private void GrowTree(ChunkBlocks chunk, Vec3i ground, int height, Ent log, Ent leaves)
    {
        int crown = ground.Z + height;

        if (crown + 1 >= HeightSize)
            return;

        for (int z = ground.Z + 1; z <= crown; z++)
            chunk[new(ground.Xy, z)] = log;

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
                        chunk[loc] = leaves;
                }
            }
        }
    }
}
