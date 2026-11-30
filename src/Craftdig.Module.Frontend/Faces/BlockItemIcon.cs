namespace Craftdig;

public class BlockItemIcon(Quad3 topQuad, Texture2D top, Quad3 leftQuad, Texture2D left, Quad3 frontQuad, Texture2D front)
{
    private static readonly Quat View = Quat.CreateFromAxisAngle(Vec3.UnitX, float.Pi / 6) *
        Quat.CreateFromAxisAngle(Vec3.UnitY, float.Pi / 4);

    private readonly Face[] faces = [new(topQuad, top, 1), new(leftQuad, left, 0.8f), new(frontQuad, front, 0.6f)];

    public void Draw(SpriteBatchWriter sprites, Vec2 position, Vec2 size)
    {
        var slot = Mat4.CreateTranslation(new Vec3(position, 0)) * Mat4.CreateScale(new Vec3(size, 1));

        foreach (var face in faces)
        {
            sprites.DrawTransformed(face.Texture, new(Vec2.Zero, face.Texture.Size),
                slot * face.ToIcon, face.Color, SpriteBatchFlip.None);
        }
    }

    private static Vec2 Project(Vec3 corner) =>
        (View * (corner - new Vec3(0.5f))).Xy * new Vec2(0.625f, -0.625f) + new Vec2(0.5f);

    private readonly struct Face
    {
        public readonly Texture2D Texture;
        public readonly Mat4 ToIcon;
        public readonly Vec4 Color;

        public Face(Quad3 quad, Texture2D texture, float shade)
        {
            Texture = texture;
            Color = new(shade, shade, shade, 1);
            // Map source texels to a unit slot in the UI's top-left coordinate system.
            var origin = Project(quad.TopLeft);
            var u = (Project(quad.TopRight) - origin) / texture.Size.X;
            var v = (Project(quad.BottomLeft) - origin) / texture.Size.Y;
            ToIcon = new(new Vec4(u, 0, 0), new Vec4(v, 0, 0), Vec4.UnitZ, new Vec4(origin, 0, 1));
        }
    }
}
