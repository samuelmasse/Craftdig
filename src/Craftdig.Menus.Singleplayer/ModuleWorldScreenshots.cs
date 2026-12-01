namespace Craftdig;

[Module]
public class ModuleWorldScreenshots(Log log, RootPngs pngs, ModuleGl gl)
{
    private readonly Dictionary<string, Texture?> cache = [];
    private int bucket;

    public Texture? this[string dir]
    {
        get
        {
            if (cache.TryGetValue(dir, out var texture))
                return texture;

            if (bucket <= 0)
                return null;

            bucket--;
            texture = Load(Path.Join(dir, "Screenshot.png"));
            cache[dir] = texture;
            return texture;
        }
    }

    public void Clear()
    {
        foreach (var texture in cache.Values)
            texture?.Dispose();

        cache.Clear();
    }

    public void RefillBucket() => bucket = 1;

    private Texture? Load(string file)
    {
        if (!File.Exists(file))
            return null;

        try
        {
            using var stream = File.OpenRead(file);
            var image = pngs.Read(stream);
            return new Texture2D(new OpenGLTextureBackend(gl, (Vec2u)image.Size))
            {
                PixelsMipmap = image.Pixels.Span,
                MagFilter = TextureFilter.Linear,
                MinFilter = TextureFilter.LinearMipmapLinear
            };
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            log.Warn("Could not read world screenshot {0}: {1}", file, e.Message);
            return null;
        }
    }
}
