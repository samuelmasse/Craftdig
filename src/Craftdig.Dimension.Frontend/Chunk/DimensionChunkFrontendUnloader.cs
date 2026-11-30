namespace Craftdig;

[Dimension]
public class DimensionChunkFrontendUnloader(
    DimensionSectionMeshTransferer meshTransferer,
    DimensionSections sections,
    DimensionChunkRenderDescheduler chunkRenderDescheduler)
{
    public void Unload(EntMutIdx chunk)
    {
        foreach (ref var section in chunk.Sections.Span)
        {
            if (section != default)
                section.TerrainMesh = meshTransferer.Free(section.TerrainMesh);

            section.Dispose();
        }

        if (!chunk.Sections.IsEmpty)
            sections.ReturnSections(chunk.Sections);

        chunk.Unrendered = 0;
        chunk.Rendered = 0;
        chunkRenderDescheduler.Remove(chunk.Cloc);
    }
}
