namespace Craftdig;

[Dimension]
public class DimensionSectionReceiver(
    DimensionSectionMeshTransferer meshTransferer,
    DimensionSections sections,
    DimensionSectionThreadBufferBag bag,
    DimensionSectionThreadOutputBag outputBag)
{
    private readonly Stopwatch watch = new();

    public void Frame()
    {
        int count = outputBag.Count;
        int received = 0;
        watch.Restart();

        while (count > 0 &&
               (received == 0 || watch.Elapsed.TotalMilliseconds < 2) &&
               outputBag.TryTake(out var output))
        {
            Receive(output);

            output.Buffer.Clear();
            bag.Add(output.Buffer);

            count--;
            received++;
        }
    }

    private void Receive(SectionThreadOutput output)
    {
        if (!sections.TryGet(output.Sloc, out var section))
            return;

        if (output.Revision != section.MeshRevision)
            return;

        section.IsMeshPending = false;
        section.TerrainMesh = meshTransferer.Transfer(
            CollectionsMarshal.AsSpan(output.Buffer),
            section.TerrainMesh);

        var chunk = section.Chunk;
        uint bit = 1u << section.Sloc.Z;

        if (section.TerrainMesh.Count > 0)
            chunk.Rendered |= bit;
        else chunk.Rendered &= ~bit;

        if (section.IsMeshDirty)
        {
            section.IsMeshDirty = false;

            if (chunk.IsReadyToRender)
                chunk.Unrendered |= bit;
        }
    }
}
