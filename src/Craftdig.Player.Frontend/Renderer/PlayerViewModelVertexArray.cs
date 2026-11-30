namespace Craftdig;

[Player]
public class PlayerViewModelVertexArray
{
    private readonly GlBufferHandle vbo;
    private readonly GlVertexArrayHandle vao;

    public GlBufferHandle Vbo => vbo;
    public GlVertexArrayHandle Vao => vao;

    public PlayerViewModelVertexArray(
        RootQuadIndexBuffer quadIndexBuffer,
        DimensionBlockProgram blockProgram,
        PlayerViewModelMesher mesher,
        PlayerGl gl)
    {
        vbo = gl.GenBuffer();
        vao = gl.GenVertexArray();
        gl.BindVertexArray(vao);
        gl.BindBuffer(GlBufferTarget.ArrayBuffer, vbo);
        gl.BindBuffer(GlBufferTarget.ElementArrayBuffer, quadIndexBuffer.Id);
        gl.BufferData(
            GlBufferTarget.ArrayBuffer,
            mesher.MaxVertices * BlockVertex.Size,
            0,
            GlBufferUsage.DynamicDraw);
        blockProgram.SetAttributes();
        gl.UnbindBuffer(GlBufferTarget.ArrayBuffer);
        gl.UnbindVertexArray();

        quadIndexBuffer.EnsureCapacity(mesher.MaxVertices);
    }
}
