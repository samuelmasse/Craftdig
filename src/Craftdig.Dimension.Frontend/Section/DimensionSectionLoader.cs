namespace Craftdig;

[Dimension]
public class DimensionSectionLoader(DimensionSectionThreadWorkQueue sectionThreadWorkQueue)
{
    public void Load(EntMutIdx section)
    {
        var chunk = section.Chunk;
        uint bit = 1u << section.Sloc.Z;

        if (section.IsMeshPending)
        {
            section.IsMeshDirty = true;
            chunk.Unrendered &= ~bit;
            return;
        }

        int revision = section.MeshRevision + 1;
        section.MeshRevision = revision;
        section.IsMeshPending = true;
        section.IsMeshDirty = false;
        sectionThreadWorkQueue.Enqueue(new(section.Sloc, revision));
        chunk.Unrendered &= ~bit;
    }
}
