namespace Craftdig;

[Dimension]
public class DimensionOverworldBiomeGenerator(ModuleNative blocks) : IBiomeGenerator
{
    public void Generate(ChunkBlocks chunk, Vec2i cloc)
    {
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
                        chunk[(x, y, z)] = blocks.GrassBlock;

                        for (int depth = 1; depth <= 2 && depth <= z; depth++)
                            chunk[(x, y, z - depth)] = blocks.DirtBlock;
                    }

                    wasAir = !solid;
                }
            }
        }
    }
}
