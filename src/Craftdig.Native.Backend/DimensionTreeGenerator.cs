namespace Craftdig;

[Dimension]
public class DimensionTreeGenerator(FnGraph graph, ModuleNative blocks, ModuleWoods woods, WorldMeta world,
    DimensionEnt dimension, DimensionTerrainLanding landing)
{
    private const int TreeCellSize = 8;
    private readonly FnGraphNode scatter = graph.Create(FnNodeType.White);
    private readonly (WoodFamily[] Species, int TotalWeight) forest = woods.ForDimension(dimension);

    public void Generate(ChunkBlocks chunk, Vec2i cloc, ReadOnlySpan<int> surface)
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

                GrowTree(chunk, new(trunk, ground), 4 + Jitter(cell + (1, 1)), Species(cell));
            }
        }
    }

    private int Jitter(Vec2i cell) => Math.Clamp((int)((scatter.GenSingle2D(cell, world.Seed) + 1) * 2), 0, 3);

    private WoodFamily Species(Vec2i cell)
    {
        var species = forest.Species;

        if (species.Length == 1)
            return species[0];

        float sample = (scatter.GenSingle2D(cell + (2, 1), world.Seed) + 1) * 0.5f * forest.TotalWeight;

        for (int i = 0; i < species.Length - 1; i++)
        {
            sample -= species[i].TreeWeight;

            if (sample <= 0)
                return species[i];
        }

        return species[^1];
    }

    private void GrowTree(ChunkBlocks chunk, Vec3i ground, int height, WoodFamily wood)
    {
        int crown = ground.Z + height;

        if (crown + 1 >= HeightSize)
            return;

        for (int z = ground.Z + 1; z <= crown; z++)
            chunk[new(ground.Xy, z)] = wood.Log;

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
                        chunk[loc] = wood.Leaves;
                }
            }
        }
    }
}
