namespace Craftdig;

[Player]
public class PlayerViewModelVertexArray
{
    public GlBufferHandle Vbo { get; }
    public GlVertexArrayHandle Vao { get; }

    public PlayerViewModelVertexArray(
        RootQuadIndexBuffer quadIndexBuffer,
        DimensionBlockProgram blockProgram,
        PlayerViewModelMesher mesher,
        PlayerGl gl)
    {
        Vbo = gl.GenBuffer();
        Vao = gl.GenVertexArray();
        gl.BindVertexArray(Vao);
        gl.BindBuffer(GlBufferTarget.ArrayBuffer, Vbo);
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
