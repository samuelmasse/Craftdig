namespace Craftdig;

[Dimension]
public class DimensionAetherBiomeGenerator(ModuleNative blocks, DimensionTreeGenerator trees)
    : IBiomeGenerator
{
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

        trees.Generate(chunk, cloc, surface, overworld: false);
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
}
