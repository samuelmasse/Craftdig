namespace Craftdig;

[Module]
public class ModuleWorldScreenshots(ModuleGl gl, RootPngs pngs)
{
    private readonly Dictionary<string, Texture?> cache = [];
    private int bucket;

    public void Clear()
    {
        foreach (var texture in cache.Values)
            texture?.Dispose();
        cache.Clear();
    }

    public void RefillBucket() => bucket = 1;

    public Texture? this[string dir]
    {
        get
        {
            if (cache.TryGetValue(dir, out var texture))
                return texture;

            if (bucket <= 0)
                return null;

            bucket--;
            var file = Path.Join(dir, "Screenshot.png");

            try
            {
                if (File.Exists(file))
                {
                    using var stream = File.OpenRead(file);
                    var image = pngs.Read(stream);
                    texture = new Texture2D(gl, (Vec2u)image.Size)
                    {
                        PixelsMipmap = image.Pixels.Span,
                        MagFilter = GlTextureMagFilter.Linear,
                        MinFilter = GlTextureMinFilter.LinearMipmapLinear
                    };
                }
            }
            catch { }

            cache[dir] = texture;
            return texture;
        }
    }
}
