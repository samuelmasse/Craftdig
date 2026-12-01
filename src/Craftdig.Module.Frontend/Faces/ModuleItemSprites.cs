namespace Craftdig;

[Module]
public class ModuleItemSprites
{
    private readonly RootCube cube;
    private readonly Dictionary<int, ItemSpriteQuad[]> meshes = [];
    private readonly int maxVertexCount;

    public int MaxVertexCount => maxVertexCount;

    public ReadOnlySpan<ItemSpriteQuad> this[int layer] => meshes[layer];

    public ModuleItemSprites(RootCube cube, ModuleEnts items, ModuleFaceAtlas atlas)
    {
        this.cube = cube;

        foreach (var item in items.Span)
        {
            if (item.IsBlock || item.MaxStack <= 0)
                continue;

            int layer = item.Faces.Front;

            if (meshes.ContainsKey(layer))
                continue;

            var mesh = Build(atlas.Image(layer));
            meshes.Add(layer, mesh);
            maxVertexCount = Math.Max(maxVertexCount, mesh.Length * 4);
        }
    }

    private ItemSpriteQuad[] Build(ImageData image)
    {
        Vec2 pixel = Vec2.One / (Vec2)image.Size;
        float depth = pixel.X;
        var quads = new List<ItemSpriteQuad>();
        var size = new Vec3(1, 1, depth);
        var corner = size * -0.5f;
        Add(cube.Front, corner, size, null);
        Add(cube.Back, corner, size, null);

        for (int y = 0; y < image.Size.Y; y++)
        {
            for (int x = 0; x < image.Size.X; x++)
            {
                if (!Solid(x, y))
                    continue;

                var edgeUv = new Vec2(x + 0.5f, y + 0.5f) * pixel;
                var min = corner + new Vec3(x * pixel.X, (image.Size.Y - 1 - y) * pixel.Y, 0);
                var texel = new Vec3(pixel, depth);

                if (!Solid(x - 1, y))
                    Add(cube.Left, min, texel, edgeUv);
                if (!Solid(x + 1, y))
                    Add(cube.Right, min, texel, edgeUv);
                if (!Solid(x, y - 1))
                    Add(cube.Top, min, texel, edgeUv);
                if (!Solid(x, y + 1))
                    Add(cube.Bottom, min, texel, edgeUv);
            }
        }

        return [.. quads];

        // Atlas rows start at the top. Use the same alpha cutoff as the block shader.
        bool Solid(int x, int y) => (uint)x < image.Size.X && (uint)y < image.Size.Y && image.Pixels.Span[y * image.Size.X + x].W >= 128;

        void Add(CubeFace face, Vec3 min, Vec3 scale, Vec2? edgeUv)
        {
            var q = face.Quad;
            var corners = new Quad3(Point(q.TopLeft), Point(q.TopRight), Point(q.BottomLeft), Point(q.BottomRight));
            quads.Add(new(corners, face.Normal, edgeUv));

            Vec3 Point(Vec3 point) => min + point * scale;
        }
    }
}
