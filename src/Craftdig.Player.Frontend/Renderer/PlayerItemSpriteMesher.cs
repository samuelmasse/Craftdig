namespace Craftdig;

[Player]
public class PlayerItemSpriteMesher(ModuleItemSprites models)
{
    public void Mesh(List<BlockVertex> vertices, Ent item, Vec3 center, Quat rotation, float size, Vec2 light)
    {
        int start = vertices.Count;
        int layer = item.Faces.Front;
        var quads = models[layer];
        int length = quads.Length * 4;
        CollectionsMarshal.SetCount(vertices, start + length);
        Write(CollectionsMarshal.AsSpan(vertices)[start..], quads, layer, center, rotation, size, light);
    }

    public int Mesh(Span<BlockVertex> vertices, Ent item, Vec3 center, Quat rotation, float size, Vec2 light)
    {
        int layer = item.Faces.Front;
        return Write(vertices, models[layer], layer, center, rotation, size, light);
    }

    private int Write(Span<BlockVertex> vertices, ReadOnlySpan<ItemSpriteQuad> quads, int layer,
        Vec3 center, Quat rotation, float size, Vec2 light)
    {
        int count = 0;

        foreach (var face in quads)
        {
            var normal = rotation * face.Normal;
            float shade = 0.76f + 0.18f * normal.Y + 0.06f * normal.Z;
            var lighting = new Vec3(shade, light.X, light.Y);
            var quad = face.Corners;
            vertices[count++] = Vertex(quad.TopLeft);
            vertices[count++] = Vertex(quad.TopRight);
            vertices[count++] = Vertex(quad.BottomLeft);
            vertices[count++] = Vertex(quad.BottomRight);

            BlockVertex Vertex(Vec3 point)
            {
                // Both broad faces use the same physical texel. The back naturally mirrors the front.
                var uv = face.EdgeUv ?? new Vec2(point.X + 0.5f, 0.5f - point.Y);
                return new(center + rotation * (point * size), lighting, new Vec3(uv, layer));
            }
        }

        return count;
    }
}
