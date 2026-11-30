namespace Craftdig;

[Player]
public class PlayerRigidRenderer(
    RootQuadIndexBuffer quadIndexBuffer,
    DimensionSharedVertexBuffer svb,
    DimensionSectionSharedVertexArray sectionSharedVertexArray,
    PlayerGl gl,
    PlayerRigidMesher mesher)
{
    private readonly List<BlockVertex> vertices = [];
    private int alloc;

    public void Mesh(Ent chunk, Vec3d origin) => mesher.MeshChunk(vertices, chunk, origin);

    public void MeshBlockParticles(Vec3d origin) => mesher.MeshBlockParticles(vertices, origin);

    public void Render()
    {
        if (vertices.Count == 0)
            return;

        quadIndexBuffer.EnsureCapacity(vertices.Count);
        svb.Alloc(ref alloc, BlockVertex.Size, vertices.Count * BlockVertex.Size);

        int address = (int)svb.Addr(alloc);
        gl.BindBuffer(GlBufferTarget.ArrayBuffer, svb.Vbo);
        gl.BufferSubData(GlBufferTarget.ArrayBuffer, address, CollectionsMarshal.AsSpan(vertices));
        gl.UnbindBuffer(GlBufferTarget.ArrayBuffer);

        gl.BindVertexArray(sectionSharedVertexArray.Vao);
        gl.DrawElementsBaseVertex(
            GlPrimitiveType.Triangles,
            quadIndexBuffer.IndexCount(vertices.Count),
            GlDrawElementsType.UnsignedInt,
            0,
            address / BlockVertex.Size);
        gl.UnbindVertexArray();

        vertices.Clear();
    }

    public void Free()
    {
        if (alloc == 0)
            return;

        svb.Free(alloc);
        alloc = 0;
    }
}
