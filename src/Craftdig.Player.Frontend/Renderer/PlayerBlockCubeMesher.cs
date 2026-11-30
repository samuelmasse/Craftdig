namespace Craftdig;

[Player]
public class PlayerBlockCubeMesher(RootCube cube, DimensionLights lights)
{
    public void Mesh(
        List<BlockVertex> vertices,
        Vec3d worldPosition,
        Vec3d origin,
        BlockFaces faces,
        float size,
        float yaw) =>
        MeshCore(vertices, worldPosition, origin, faces, size, 0, yaw);

    public void MeshOverlay(
        List<BlockVertex> vertices,
        Vec3d worldPosition,
        Vec3d origin,
        BlockFaces faces,
        float size,
        int overlayTexture) =>
        MeshCore(vertices, worldPosition, origin, faces, size, overlayTexture, 0);

    private void MeshCore(
        List<BlockVertex> vertices,
        Vec3d worldPosition,
        Vec3d origin,
        BlockFaces faces,
        float size,
        int overlayTexture,
        float yaw)
    {
        var center = (Vec3)(worldPosition.Swizzle() - origin);
        var rotation = Quat.CreateFromAxisAngle(Vec3.UnitY, yaw);

        AddQuad(cube.Front, 0.8f, faces.Front);
        AddQuad(cube.Back, 0.8f, faces.Back);
        AddQuad(cube.Left, 0.6f, faces.Left);
        AddQuad(cube.Right, 0.6f, faces.Right);
        AddQuad(cube.Top, 1f, faces.Top);
        AddQuad(cube.Bottom, 0.5f, faces.Bottom);

        void AddQuad(CubeFace face, float shadow, int texture)
        {
            if (overlayTexture != 0)
                texture = overlayTexture;

            var quad = face.Quad;
            var normal = rotation * face.Normal;
            var samplePosition = worldPosition + (Vec3d)normal.Swizzle() * (size / 2 + 0.01f);
            var levels = lights.Get(samplePosition.ToLoc());
            var lighting = new Vec3(
                shadow,
                levels.Sky / (float)LightLevel.Max,
                levels.Block / (float)LightLevel.Max);

            vertices.Add(new(Vertex(quad.TopLeft), lighting, (0, 1, texture)));
            vertices.Add(new(Vertex(quad.TopRight), lighting, (1, 1, texture)));
            vertices.Add(new(Vertex(quad.BottomLeft), lighting, (0, 0, texture)));
            vertices.Add(new(Vertex(quad.BottomRight), lighting, (1, 0, texture)));
        }

        Vec3 Vertex(Vec3 corner) => center + rotation * ((corner - new Vec3(0.5f)) * size);
    }
}
