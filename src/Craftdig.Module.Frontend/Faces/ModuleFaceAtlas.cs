namespace Craftdig;

[Module]
public class ModuleFaceAtlas(ModuleGl gl, ModuleImages imgs)
{
    private const uint TileSize = 0x10;

    private readonly GlTextureHandle texture = CreateTexture(gl);
    private readonly Dictionary<FaceImage, int> indices = [];
    private readonly List<ImageData> images = [new((0x10, 0x10), new Vec4u8[0x100])];
    private int lastCount;
    private int textureDepth;

    public int this[FaceImage source]
    {
        get
        {
            if (indices.TryGetValue(source, out int val))
                return val;

            images.Add(imgs[source]);
            indices.Add(source, images.Count - 1);

            return images.Count - 1;
        }
    }

    public ImageData Image(int layer) => images[layer];

    public void Bind(GlTextureUnit unit)
    {
        if (lastCount != images.Count)
            BuildAtlas();

        gl.ActiveTexture(unit);
        gl.BindTexture(GlTextureTarget.Texture2DArray, texture);
        gl.ResetActiveTexture();
    }

    public void Unbind(GlTextureUnit unit)
    {
        gl.ActiveTexture(unit);
        gl.UnbindTexture(GlTextureTarget.Texture2DArray);
        gl.ResetActiveTexture();
    }

    private void BuildAtlas()
    {
        int start = lastCount;
        if (textureDepth <= images.Count)
        {
            ResizeTexture((int)BitOperations.RoundUpToPowerOf2((uint)(images.Count + 1)));
            start = 0;
        }

        for (int i = start; i < images.Count; i++)
            WriteImage(i);

        gl.ActiveTexture(GlTextureUnit.Texture0);
        gl.BindTexture(GlTextureTarget.Texture2DArray, texture);
        gl.GenerateMipmap(GlTextureTarget.Texture2DArray);
        gl.UnbindTexture(GlTextureTarget.Texture2DArray);
        gl.ResetActiveTexture();

        lastCount = images.Count;
    }

    private void WriteImage(int index)
    {
        var image = images[index];

        gl.ActiveTexture(GlTextureUnit.Texture0);
        gl.BindTexture(GlTextureTarget.Texture2DArray, texture);

        gl.TexSubImage3D(
            GlTextureTarget.Texture2DArray,
            0,
            (0, 0, index),
            new(TileSize, TileSize, 1),
            GlPixelFormat.Rgba,
            GlPixelType.UnsignedByte,
            image.Pixels.Span);

        gl.UnbindTexture(GlTextureTarget.Texture2DArray);
        gl.ResetActiveTexture();
    }

    private void ResizeTexture(int depth)
    {
        gl.ActiveTexture(GlTextureUnit.Texture0);
        gl.BindTexture(GlTextureTarget.Texture2DArray, texture);

        gl.TexImage3D(GlTextureTarget.Texture2DArray,
            0,
            GlInternalFormat.Rgba,
            new(TileSize, TileSize, (uint)depth),
            0,
            GlPixelFormat.Rgba,
            GlPixelType.UnsignedByte,
            0);

        gl.UnbindTexture(GlTextureTarget.Texture2DArray);
        gl.ResetActiveTexture();

        textureDepth = depth;
    }

    private static GlTextureHandle CreateTexture(ModuleGl gl)
    {
        var id = gl.GenTexture();
        gl.ActiveTexture(GlTextureUnit.Texture0);
        gl.BindTexture(GlTextureTarget.Texture2DArray, id);
        gl.TexParameteri(GlTextureTarget.Texture2DArray, GlTextureParameterName.TextureMagFilter, (int)GlTextureMagFilter.Nearest);
        gl.TexParameteri(GlTextureTarget.Texture2DArray, GlTextureParameterName.TextureMinFilter, (int)GlTextureMinFilter.NearestMipmapLinear);
        gl.TexParameteri(GlTextureTarget.Texture2DArray, GlTextureParameterName.TextureWrapS, (int)GlTextureWrapMode.Repeat);
        gl.TexParameteri(GlTextureTarget.Texture2DArray, GlTextureParameterName.TextureWrapT, (int)GlTextureWrapMode.Repeat);
        gl.UnbindTexture(GlTextureTarget.Texture2DArray);
        gl.ResetActiveTexture();
        return id;
    }
}
