namespace Craftdig;

[Player]
public class PlayerSelectionOutline
{
    private readonly PlayerGl gl;
    private readonly ShaderProgram program;
    private readonly GlVertexArrayHandle vao;
    private readonly int clipFromBlock;
    private readonly int viewportSize;

    public PlayerSelectionOutline(PlayerGl gl, ModuleFiles files)
    {
        this.gl = gl;
        using var vert = new ShaderStage(gl, files.ReadAllText("Shaders/Selection.vert"), GlShaderType.VertexShader);
        using var frag = new ShaderStage(gl, files.ReadAllText("Shaders/Selection.frag"), GlShaderType.FragmentShader);
        program = new(gl, "Block selection outline", [vert, frag]);
        clipFromBlock = gl.GetUniformLocation(program.Id, nameof(clipFromBlock));
        viewportSize = gl.GetUniformLocation(program.Id, nameof(viewportSize));
        vao = gl.GenVertexArray();
    }

    public void Render(Vec3 offset, Box3 bounds, Mat4 clipFromWorld, Vec2 canvas)
    {
        var transform = clipFromWorld * Mat4.CreateTranslation(offset + bounds.Min.Swizzle()) * Mat4.CreateScale(bounds.Size.Swizzle());
        gl.UseProgram(program.Id);
        gl.ProgramUniformMatrix4fv(program.Id, clipFromBlock, in transform);
        gl.ProgramUniform2f(program.Id, viewportSize, canvas);
        gl.BindVertexArray(vao);
        gl.DepthMask(false);
        gl.Enable(GlEnableCap.Blend);
        gl.BlendFunc(GlBlendingFactor.SrcAlpha, GlBlendingFactor.OneMinusSrcAlpha);
        gl.DrawArrays(GlPrimitiveType.Triangles, 0, 12 * 6);
        gl.ResetBlendFunc();
        gl.Disable(GlEnableCap.Blend);
        gl.ResetDepthMask();
        gl.UnbindVertexArray();
        gl.UnuseProgram();
    }
}
