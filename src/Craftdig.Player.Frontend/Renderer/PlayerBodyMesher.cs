namespace Craftdig;

[Player]
public class PlayerBodyMesher(
    RootCube cube,
    ModuleFaceAtlas faceAtlas,
    DimensionLights lights)
{
    private readonly int bodyTexture = faceAtlas["PlayerBody"];
    private readonly int headTexture = faceAtlas["PlayerHead"];
    private readonly int faceTexture = faceAtlas["PlayerFace"];

    public void Mesh(
        List<BlockVertex> vertices,
        Vec3d worldPosition,
        Vec3 lookAt,
        Vec3 origin)
    {
        var position = (Vec3)worldPosition.Swizzle();
        var levels = lights.Get(worldPosition.ToLoc());
        float sky = levels.Sky / (float)LightLevel.Max;
        float block = levels.Block / (float)LightLevel.Max;

        AddBox(
            vertices,
            new(position - Vec3.UnitY, (0.6f, 1.2f, 0.35f), Vec3.UnitX, Vec3.UnitY, Vec3.UnitZ, origin, sky, block),
            bodyTexture,
            bodyTexture);

        var forward = lookAt.Swizzle().NormalizedOr(Vec3.UnitZ);
        var right = Vec3.Cross(Vec3.UnitY, forward).NormalizedOr(Vec3.UnitX);
        var up = Vec3.Cross(forward, right).NormalizedOr(Vec3.UnitY);

        AddBox(
            vertices,
            new(position - Vec3.UnitY * 0.12f, (0.5f, 0.5f, 0.6f), right, up, forward, origin, sky, block),
            headTexture,
            faceTexture);
    }

    private void AddBox(
        List<BlockVertex> vertices,
        BoxFrame frame,
        int texture,
        int frontTexture)
    {
        AddQuad(vertices, frame, cube.Front, frontTexture);
        AddQuad(vertices, frame, cube.Back, texture);
        AddQuad(vertices, frame, cube.Left, texture);
        AddQuad(vertices, frame, cube.Right, texture);
        AddQuad(vertices, frame, cube.Top, texture);
        AddQuad(vertices, frame, cube.Bottom, texture);
    }

    private static void AddQuad(
        List<BlockVertex> vertices,
        BoxFrame frame,
        CubeFace face,
        int texture)
    {
        var normal = frame.Right * face.Normal.X + frame.Up * face.Normal.Y + frame.Forward * face.Normal.Z;
        float shadow = normal.Y > 0.5f ? 1f : normal.Y < -0.5f ? 0.5f : 0.7f;
        var lighting = new Vec3(shadow, frame.Sky, frame.Block);
        var quad = face.Quad;

        vertices.Add(new(Vertex(frame, quad.TopLeft), lighting, (0, 0, texture)));
        vertices.Add(new(Vertex(frame, quad.TopRight), lighting, (1, 0, texture)));
        vertices.Add(new(Vertex(frame, quad.BottomLeft), lighting, (0, 1, texture)));
        vertices.Add(new(Vertex(frame, quad.BottomRight), lighting, (1, 1, texture)));
    }

    private static Vec3 Vertex(BoxFrame frame, Vec3 corner)
    {
        var local = (corner - new Vec3(0.5f)) * frame.Size;
        return frame.Center - frame.Origin + frame.Right * local.X + frame.Up * local.Y + frame.Forward * local.Z;
    }

    private readonly record struct BoxFrame(
        Vec3 Center,
        Vec3 Size,
        Vec3 Right,
        Vec3 Up,
        Vec3 Forward,
        Vec3 Origin,
        float Sky,
        float Block);
}
