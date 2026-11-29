namespace Craftdig;

using BigGustave;

[Module]
public class ModuleMultiplayerServerIcons(ModuleGl gl)
{
    private readonly Dictionary<byte[], Texture?> textures = [];

    public void Clear()
    {
        foreach (var texture in textures.Values)
            texture?.Dispose();
        textures.Clear();
    }

    public Texture? this[byte[] bytes]
    {
        get
        {
            if (!textures.TryGetValue(bytes, out var texture))
            {
                texture = Load(bytes);
                textures[bytes] = texture;
            }

            return texture;
        }
    }

    private Texture? Load(byte[] bytes)
    {
        try
        {
            var png = Png.Open(bytes);
            var pixels = GetPixels(png);

            return new Texture2D(gl, ((uint)png.Width, (uint)png.Height))
            {
                PixelsMipmap = pixels,
                MagFilter = GlTextureMagFilter.Nearest,
                MinFilter = GlTextureMinFilter.NearestMipmapLinear
            };
        }
        catch
        {
            return null;
        }
    }

    private Vec4u8[] GetPixels(Png image)
    {
        Vec4u8[] array = new Vec4u8[image.Width * image.Height];
        for (int i = 0; i < image.Height; i++)
        {
            for (int j = 0; j < image.Width; j++)
            {
                Pixel pixel = image.GetPixel(j, i);
                array[(image.Height - 1 - i) * image.Width + j] = (pixel.R, pixel.G, pixel.B, pixel.A);
            }
        }

        return array;
    }
}
