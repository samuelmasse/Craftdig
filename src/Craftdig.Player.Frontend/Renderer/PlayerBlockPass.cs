namespace Craftdig;

[Player]
public class PlayerBlockPass(
    ModuleFaceAtlas blockAtlas,
    WorldSky sky,
    DimensionEnt dimension,
    DimensionBlockProgram blockProgram,
    DimensionSectionSharedVertexArray sectionSharedVertexArray,
    PlayerGl gl)
{
    public void Begin(Vec2 canvas, Mat4 view, Mat4 projection)
    {
        float skyStrength = sky.Strength;
        var skyColor = dimension.HasSkyLight ? new Vec3(84, 145, 255) * (0.15f + 0.85f * skyStrength) : Vec3.Zero;

        gl.Viewport((Vec2u)canvas);
        gl.ClearColor(new Vec4(skyColor / 0xFF, 1));
        gl.ClearDepth(1f);
        gl.Clear(GlClearBufferMask.DepthBufferBit | GlClearBufferMask.ColorBufferBit);
        gl.ResetClearDepth();
        gl.ResetClearColor();

        gl.Enable(GlEnableCap.DepthTest);
        gl.DepthFunc(GlDepthFunction.Less);
        gl.Enable(GlEnableCap.CullFace);
        gl.CullFace(GlTriangleFace.Back);

        gl.UseProgram(blockProgram.Id);
        blockProgram.View = view;
        blockProgram.Projection = projection;
        blockProgram.SkyStrength = skyStrength;
        blockAtlas.Bind(blockProgram.SamplerTexture);
    }

    public void BeginTerrain() => gl.BindVertexArray(sectionSharedVertexArray.Vao);

    public void EndTerrain()
    {
        gl.UnbindVertexArray();
        blockProgram.Offset = default;
    }

    public void EndBlockPass()
    {
        blockAtlas.Unbind(blockProgram.SamplerTexture);
        gl.UnuseProgram();
        gl.ResetCullFace();
        gl.Disable(GlEnableCap.CullFace);
    }

    public void EndFrame()
    {
        gl.ResetDepthFunc();
        gl.Disable(GlEnableCap.DepthTest);
        gl.ResetViewport();
    }
}
