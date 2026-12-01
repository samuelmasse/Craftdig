namespace Craftdig;

[Module]
public class ModuleMultiplayerServerIcons(Log log, RootPngs pngs, ModuleGl gl)
{
    private readonly Dictionary<ulong, Texture?> textures = [];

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

    public void Clear()
    {
        foreach (var texture in textures.Values)
            texture?.Dispose();

        textures.Clear();
    }

    private Texture? Load(byte[] bytes)
    {
        if (!IsPngSignature(bytes))
            return null;

        try
        {
            using var stream = new MemoryStream(bytes, writable: false);
            var image = pngs.Read(stream);

            return new Texture2D(new OpenGLTextureBackend(gl, (Vec2u)image.Size))
            {
                PixelsMipmap = image.Pixels.Span,
                MagFilter = TextureFilter.Nearest,
                MinFilter = TextureFilter.NearestMipmapLinear
            };
        }
        catch (Exception e) when (e is IOException or InvalidDataException)
        {
            log.Warn("Could not decode multiplayer server icon: {0}", e.Message);
            return null;
        }
    }

    private static bool IsPngSignature(ReadOnlySpan<byte> bytes) =>
        bytes.Length >= 8 && bytes[..8].SequenceEqual("\x89PNG\r\n\x1a\n"u8);
}
