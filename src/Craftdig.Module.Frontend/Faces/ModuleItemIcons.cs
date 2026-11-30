namespace Craftdig;

[ModuleLoader]
public class ModuleItemIcons(RootCube cube, ModuleEntsMut items, ModuleFaceAtlas atlas, ModuleGl gl)
{
    private readonly Dictionary<int, Texture2D> textures = [];

    public void Run()
    {
        foreach (var item in items.Span)
        {
            if (item.MaxStack <= 0 || item.ItemTexture != null)
                continue;

            var entry = items[item.ModuleName];
            var faces = item.Faces;

            if (item.IsBlock)
            {
                entry.BlockItemIcon = new(
                    cube.Top.Quad, Texture(faces.Top),
                    cube.Left.Quad, Texture(faces.Left),
                    cube.Front.Quad, Texture(faces.Front));
            }
            else entry.ItemTexture = Texture(faces.Front);
        }
    }

    private Texture2D Texture(int layer)
    {
        if (textures.TryGetValue(layer, out var texture))
            return texture;

        var image = atlas.Image(layer);
        texture = new Texture2D(gl, (Vec2u)image.Size)
        {
            Pixels = image.Pixels.Span,
            MagFilter = GlTextureMagFilter.Nearest,
            MinFilter = GlTextureMinFilter.Nearest,
            WrapS = GlTextureWrapMode.ClampToEdge,
            WrapT = GlTextureWrapMode.ClampToEdge,
        };
        textures.Add(layer, texture);
        return texture;
    }
}
