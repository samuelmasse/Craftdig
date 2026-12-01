namespace Craftdig;

[Player]
public class PlayerScreenshot(WorldPaths paths, PlayerGl gl, PlayerRenderer renderer)
{
    private const int Size = 512;

    public void Run()
    {
        var pixels = CapturePixels(new(Size, Size));
        SavePng(pixels, Size, Size);
    }

    private Vec4u8[] CapturePixels(Vec2u size)
    {
        var pixels = new Vec4u8[(int)size.X * (int)size.Y];
        var framebuffer = gl.GenFramebuffer();
        gl.BindFramebuffer(GlFramebufferTarget.Framebuffer, framebuffer);

        using var texture = new Texture2D(new OpenGLTextureBackend(gl, size))
        {
            Pixels = pixels,
            MinFilter = TextureFilter.Linear,
            MagFilter = TextureFilter.Linear
        };
        gl.ActiveTexture(GlTextureUnit.Texture0);
        gl.BindTexture(GlTextureTarget.Texture2D, texture.GetGlHandle());
        gl.FramebufferTexture2D(
            GlFramebufferTarget.Framebuffer,
            GlFramebufferAttachment.ColorAttachment0,
            GlTextureTarget.Texture2D,
            texture.GetGlHandle(),
            0);
        gl.UnbindTexture(GlTextureTarget.Texture2D);
        gl.ResetActiveTexture();

        var depth = gl.GenRenderbuffer();
        gl.BindRenderbuffer(GlRenderbufferTarget.Renderbuffer, depth);
        gl.RenderbufferStorage(GlRenderbufferTarget.Renderbuffer, GlInternalFormat.DepthComponent24, size);
        gl.FramebufferRenderbuffer(
            GlFramebufferTarget.Framebuffer,
            GlFramebufferAttachment.DepthAttachment,
            GlRenderbufferTarget.Renderbuffer,
            depth);
        gl.UnbindRenderbuffer(GlRenderbufferTarget.Renderbuffer);

        gl.DrawBuffers([GlDrawBufferMode.ColorAttachment0]);
        renderer.Render(size, null);
        gl.ResetDrawBuffers();

        gl.PixelStorei(GlPixelStoreParameter.PackAlignment, 1);
        gl.ReadBuffer(GlReadBufferMode.ColorAttachment0);
        gl.ReadPixels(size, GlPixelFormat.Rgba, GlPixelType.UnsignedByte, pixels.AsSpan());
        gl.ResetReadBuffer();
        gl.ResetPixelStore(GlPixelStoreParameter.PackAlignment);

        gl.UnbindFramebuffer(GlFramebufferTarget.Framebuffer);
        gl.DeleteFramebuffer(framebuffer);
        gl.DeleteRenderbuffer(depth);
        return pixels;
    }

    private void SavePng(Vec4u8[] pixels, int width, int height)
    {
        var png = PngBuilder.Create(width, height, true);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                var (r, g, b, a) = pixels[y * width + x];
                png.SetPixel(new(r, g, b, a, false), x, height - 1 - y);
            }
        }

        File.WriteAllBytes(Path.Join(paths.Root, "Screenshot.png"), png.Save());
    }
}
