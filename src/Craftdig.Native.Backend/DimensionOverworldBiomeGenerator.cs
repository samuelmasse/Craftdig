namespace Craftdig;

[Dimension]
public class DimensionOverworldBiomeGenerator(ModuleNative blocks, DimensionTreeGenerator trees, DimensionCaveGenerator caves,
    DimensionOreGenerator ores)
    : IBiomeGenerator
{
    public void Generate(ChunkBlocks chunk, Vec2i cloc)
    {
        Span<int> surface = stackalloc int[SectionSize * SectionSize];
        surface.Fill(-1);
        int topSection = SectionHeight - 1;

        while (topSection >= 0 && chunk.TryGetUniform(topSection, out var uniform) && !uniform.IsSolid)
            topSection--;

        int top = (topSection + 1) * SectionSize - 1;

        for (int y = 0; y < SectionSize; y++)
        {
            for (int x = 0; x < SectionSize; x++)
            {
                bool wasAir = true;

                for (int z = top; z >= 0; z--)
                {
                    bool solid = chunk[(x, y, z)].IsSolid;

                    if (solid && wasAir)
                    {
                        ref int ground = ref surface[y * SectionSize + x];

                        if (ground < 0)
                            ground = z;

                        chunk[(x, y, z)] = blocks.GrassBlock;

                        for (int depth = 1; depth <= 2 && depth <= z; depth++)
                        {
                            var below = new Vec3i(x, y, z - depth);

                            if (chunk[below] == blocks.StoneBlock)
                                chunk[below] = blocks.DirtBlock;
                        }
                    }

                    wasAir = !solid;
                }
            }
        }

        caves.Carve(chunk, cloc, surface, topSection);
        ores.Generate(chunk, cloc);
        trees.Generate(chunk, cloc, surface);
    }
}
