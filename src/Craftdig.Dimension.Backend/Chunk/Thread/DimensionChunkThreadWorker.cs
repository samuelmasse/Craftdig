namespace Craftdig;

[Dimension]
public class DimensionChunkThreadWorker(
    DimensionTerrainGenerator chunkGenerator,
    DimensionBiomeGenerator biomeGenerator,
    DimensionChunkLightBuilder lightBuilder,
    DimensionBlocksAllocator allocator,
    DimensionChunkThreadOutputBag output)
{
    public void Work(ChunkThreadInput input)
    {
        if (input.MissingSections != 0)
        {
            bool whole = input.MissingSections == uint.MaxValue;
            var generated = whole ? input.Blocks : new ChunkBlocks(allocator);
            chunkGenerator.Generate(generated, input.Cloc);
            biomeGenerator.Generate(generated, input.Cloc);

            for (int sz = 0; sz < SectionHeight; sz++)
            {
                if ((input.MissingSections & (1u << sz)) == 0)
                    continue;

                generated.Pack(sz);
                if (!whole)
                    input.Blocks.TakeSection(sz, generated);
            }

            if (!whole)
                generated.Fill(default);
        }

        var light = lightBuilder.Build(input.Blocks, input.Cloc);
        output.Add(new(input.Blocks, input.Cloc, input.MissingSections, light));
    }
}
