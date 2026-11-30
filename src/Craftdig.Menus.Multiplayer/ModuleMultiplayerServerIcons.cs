namespace Craftdig;

[Module]
public class ModuleMultiplayerServerIcons(RootPngs pngs, ModuleGl gl)
{
    private readonly Dictionary<ulong, Texture?> textures = [];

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
            ulong key = XxHash3.HashToUInt64(bytes);

            if (!textures.TryGetValue(key, out var texture))
            {
                texture = Load(bytes);
                textures[key] = texture;
            }

            return texture;
        }
    }

    private Texture? Load(byte[] bytes)
    {
        if (!IsPngSignature(bytes))
            return null;

        try
        {
            using var stream = new MemoryStream(bytes, writable: false);
            var image = pngs.Read(stream);

            return new Texture2D(gl, (Vec2u)image.Size)
            {
                PixelsMipmap = image.Pixels.Span,
                MagFilter = GlTextureMagFilter.Nearest,
                MinFilter = GlTextureMinFilter.NearestMipmapLinear
            };
        }
        catch
        {
            return null;
        }
    }

    private bool IsPngSignature(ReadOnlySpan<byte> bytes) =>
        bytes.Length >= 8 && bytes[..8].SequenceEqual("\x89PNG\r\n\x1a\n"u8);
}
