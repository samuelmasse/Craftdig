namespace Craftdig;

[Player]
public class PlayerViewModelRenderer(
    RootQuadIndexBuffer quadIndexBuffer,
    ModuleFaceAtlas faceAtlas,
    WorldSky sky,
    DimensionBlockProgram blockProgram,
    PlayerGl gl,
    PlayerViewModelVertexArray vertexArray,
    PlayerViewModelSetup setup)
{
    private readonly BlockVertex[] vertices = new BlockVertex[setup.MaxVertices];

    public void Render(Vec2 canvas)
    {
        int count = setup.Mesh(vertices);

        if (count == 0)
            return;

        setup.PrepareCamera(canvas);
        BeginPass(canvas);

        gl.BindBuffer(GlBufferTarget.ArrayBuffer, vertexArray.Vbo);
        gl.BufferSubData(GlBufferTarget.ArrayBuffer, 0, vertices.AsSpan(0, count));
        gl.UnbindBuffer(GlBufferTarget.ArrayBuffer);

        gl.BindVertexArray(vertexArray.Vao);
        gl.DrawElements(
            GlPrimitiveType.Triangles,
            quadIndexBuffer.IndexCount(count),
            GlDrawElementsType.UnsignedInt,
            0);
        gl.UnbindVertexArray();

        EndPass();
    }

    private void BeginPass(Vec2 canvas)
    {
        gl.Viewport((Vec2u)canvas);
        gl.ClearDepth(1);
        gl.Clear(GlClearBufferMask.DepthBufferBit);
        gl.ResetClearDepth();
        gl.Enable(GlEnableCap.DepthTest);
        gl.DepthFunc(GlDepthFunction.Less);
        gl.Enable(GlEnableCap.CullFace);
        gl.CullFace(GlTriangleFace.Back);

        gl.UseProgram(blockProgram.Id);
        blockProgram.View = setup.View;
        blockProgram.Projection = setup.Projection;
        blockProgram.Offset = default;
        blockProgram.SkyStrength = sky.Strength;
        faceAtlas.Bind(blockProgram.SamplerTexture);
    }

    private void EndPass()
    {
        faceAtlas.Unbind(blockProgram.SamplerTexture);
        gl.UnuseProgram();
        gl.ResetCullFace();
        gl.Disable(GlEnableCap.CullFace);
        gl.ResetDepthFunc();
        gl.Disable(GlEnableCap.DepthTest);
        gl.ResetViewport();
    }
}
