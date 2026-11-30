namespace Craftdig;

[Player]
public class PlayerViewModelMesher(
    RootCube cube,
    ModuleFaceAtlas faceAtlas,
    ModuleItemSprites models,
    PlayerItemSpriteMesher sprites)
{
    private const float BlockScale = 0.4f;
    private const float SpriteScale = 0.68f;
    private const float ColumnWidth = 0.25f;
    private const float CapV = 0.75f;
    private const int InnerColumn = 0;
    private const int UnderColumn = 1;
    private const int OuterColumn = 2;
    private const int LitColumn = 3;
    private const int ShoulderCapColumn = 0;
    private const int FistCapColumn = 1;

    public static readonly Vec3 ArmShoulderRest = (0.48f, -0.84f, -0.53f);
    private static readonly Vec3 ArmSize = (0.25f, 0.75f, 0.25f);
    private static readonly Vec3 ArmShoulderPivot = (0.5f, 0, 0.5f);
    private static readonly Quat ArmRestOrientation =
        Quat.CreateFromAxisAngle(Vec3.UnitY, float.DegreesToRadians(45)) *
        Quat.CreateFromAxisAngle(Vec3.UnitZ, float.DegreesToRadians(120)) *
        Quat.CreateFromAxisAngle(Vec3.UnitX, float.DegreesToRadians(200)) *
        Quat.CreateFromAxisAngle(Vec3.UnitY, float.DegreesToRadians(-135)) *
        Quat.CreateFromAxisAngle(Vec3.UnitZ, 0.1f);

    private static readonly Vec3 HandRest = (0.56f, -0.52f, -0.72f);
    private static readonly Vec3 BlockCenterPivot = new(0.5f);
    private static readonly float HandRestYaw = float.DegreesToRadians(45);
    // The right-hand display transform is relative to the hand before its 45-degree block yaw.
    private static readonly Quat SpriteHandBasis = Quat.CreateFromAxisAngle(Vec3.UnitY, -HandRestYaw);
    private static readonly Vec3 SpriteOffset = new Vec3(1.13f, 3.2f, 1.13f) / 16f;
    private static readonly Quat SpriteRestRotation =
        Quat.CreateFromAxisAngle(Vec3.UnitY, float.DegreesToRadians(-90)) *
        Quat.CreateFromAxisAngle(Vec3.UnitZ, float.DegreesToRadians(25));
    private static readonly QuadUvs FullUvs = new((0, 1), (1, 1), (0, 0), (1, 0));

    private readonly int maxVertices = Math.Max(24, models.MaxVertexCount);
    private readonly int armTexture = faceAtlas["PlayerArm"];

    public int MaxVertices => maxVertices;

    public int Mesh(
        Span<BlockVertex> vertices,
        PlayerViewModelPose pose,
        Ent item,
        float sky,
        float block)
    {
        int count = 0;

        if (item != default && !item.IsBlock)
        {
            var swing = HandRotation(pose.Rotation) * SpriteHandBasis;
            var center = HandRest + pose.Offset.Swizzle() + swing * SpriteOffset;
            return sprites.Mesh(vertices, item, center, swing * SpriteRestRotation, SpriteScale, (sky, block));
        }

        if (item != default)
            MeshBlock(vertices, ref count, pose, item, sky, block);
        else MeshArm(vertices, ref count, pose, sky, block);

        return count;
    }

    private void MeshArm(
        Span<BlockVertex> vertices,
        ref int count,
        PlayerViewModelPose pose,
        float sky,
        float block)
    {
        var transform = new QuadTransform(
            ArmSize,
            ArmShoulderPivot,
            ArmShoulderRest + pose.Offset.Swizzle(),
            PoseRotation(pose.Rotation) * ArmRestOrientation,
            sky,
            block);

        AddQuad(vertices, ref count, cube.Left, transform, armTexture, ArmSideUvs(LitColumn));
        AddQuad(vertices, ref count, cube.Back, transform, armTexture, ArmSideUvs(InnerColumn));
        AddQuad(vertices, ref count, cube.Front, transform, armTexture, ArmSideUvs(OuterColumn));
        AddQuad(vertices, ref count, cube.Right, transform, armTexture, ArmSideUvs(UnderColumn));
        AddQuad(vertices, ref count, cube.Top, transform, armTexture, ArmCapUvs(FistCapColumn));
        AddQuad(vertices, ref count, cube.Bottom, transform, armTexture, ArmCapUvs(ShoulderCapColumn));
    }

    private void MeshBlock(
        Span<BlockVertex> vertices,
        ref int count,
        PlayerViewModelPose pose,
        Ent item,
        float sky,
        float block)
    {
        var transform = new QuadTransform(
            new(BlockScale),
            BlockCenterPivot,
            HandRest + pose.Offset.Swizzle(),
            HandRotation(pose.Rotation),
            sky,
            block);
        var faces = item.Faces;

        AddQuad(vertices, ref count, cube.Top, transform, faces.Top, FullUvs);
        AddQuad(vertices, ref count, cube.Bottom, transform, faces.Bottom, FullUvs);
        AddQuad(vertices, ref count, cube.Front, transform, faces.Front, FullUvs);
        AddQuad(vertices, ref count, cube.Back, transform, faces.Back, FullUvs);
        AddQuad(vertices, ref count, cube.Left, transform, faces.Left, FullUvs);
        AddQuad(vertices, ref count, cube.Right, transform, faces.Right, FullUvs);
    }

    private static void AddQuad(
        Span<BlockVertex> vertices,
        ref int count,
        CubeFace face,
        QuadTransform transform,
        int textureLayer,
        QuadUvs uvs)
    {
        var normal = transform.Rotation * face.Normal;
        float shadow = normal.Y > 0.5f ? 1 : normal.Y < -0.5f ? 0.5f : 0.72f;
        var lighting = new Vec3(shadow, transform.Sky, transform.Block);
        var quad = face.Quad;

        vertices[count++] = new(Vertex(quad.TopLeft), lighting, (uvs.TopLeft.X, uvs.TopLeft.Y, textureLayer));
        vertices[count++] = new(Vertex(quad.TopRight), lighting, (uvs.TopRight.X, uvs.TopRight.Y, textureLayer));
        vertices[count++] = new(Vertex(quad.BottomLeft), lighting, (uvs.BottomLeft.X, uvs.BottomLeft.Y, textureLayer));
        vertices[count++] = new(Vertex(quad.BottomRight), lighting, (uvs.BottomRight.X, uvs.BottomRight.Y, textureLayer));

        Vec3 Vertex(Vec3 corner) => transform.Rotation * ((corner - transform.Pivot) * transform.Size) + transform.Origin;
    }

    private static QuadUvs ArmSideUvs(int column)
    {
        float u0 = column * ColumnWidth;
        float u1 = u0 + ColumnWidth;
        return new((u0, 0), (u1, 0), (u0, CapV), (u1, CapV));
    }

    private static QuadUvs ArmCapUvs(int column)
    {
        float u0 = column * ColumnWidth;
        float u1 = u0 + ColumnWidth;
        return new((u0, CapV), (u1, CapV), (u0, 1), (u1, 1));
    }

    private static Quat PoseRotation(Vec3 rotation) =>
        Quat.CreateFromAxisAngle(Vec3.UnitY, -rotation.Z) *
        Quat.CreateFromAxisAngle(Vec3.UnitX, -rotation.X) *
        Quat.CreateFromAxisAngle(Vec3.UnitZ, -rotation.Y);

    private static Quat HandRotation(Vec3 rotation) =>
        Quat.CreateFromAxisAngle(Vec3.UnitY, HandRestYaw - rotation.Z) *
        Quat.CreateFromAxisAngle(Vec3.UnitZ, -rotation.Y) *
        Quat.CreateFromAxisAngle(Vec3.UnitX, -rotation.X);

    private readonly record struct QuadTransform(
        Vec3 Size,
        Vec3 Pivot,
        Vec3 Origin,
        Quat Rotation,
        float Sky,
        float Block);

    private readonly record struct QuadUvs(
        Vec2 TopLeft,
        Vec2 TopRight,
        Vec2 BottomLeft,
        Vec2 BottomRight);
}
