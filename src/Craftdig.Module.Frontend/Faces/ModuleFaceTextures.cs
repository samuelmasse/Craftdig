namespace Craftdig;

[Module]
public class ModuleFaceTextures(ModuleGl gl, ModuleImages images)
{
    private readonly Dictionary<FaceImage, Texture2D> textures = [];

    public Texture2D this[FaceImage source]
    {
        get
        {
            if (!textures.TryGetValue(source, out var value))
            {
                var data = images[source];

                value = new Texture2D(gl, (Vec2u)data.Size)
                {
                    PixelsMipmap = data.Pixels.Span,
                    MagFilter = GlTextureMagFilter.Nearest,
                    MinFilter = GlTextureMinFilter.NearestMipmapLinear,
                    WrapS = GlTextureWrapMode.Repeat,
                    WrapT = GlTextureWrapMode.Repeat,
                };

                textures.Add(source, value);
            }

            return value;
        }
    }
}
