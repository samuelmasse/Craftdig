namespace Craftdig;

[Player]
public class PlayerNameplateCamera(
    RootCanvas canvas,
    WorldTick tick,
    DimensionRemoteInterpolation interpolation,
    PlayerEnt player,
    PlayerCamera camera,
    PlayerPerspective perspective,
    PlayerCrouch crouch)
{
    private const float LineHeightInBlocks = 0.24f;
    private const float MaxDistanceInBlocks = 64;
    private ProjectionFrame frame;

    public bool BeginFrame()
    {
        if (canvas.Size.X == 0 || canvas.Size.Y == 0)
            return false;

        var origin = Vec3d.Lerp(player.PrevPosition, player.Position, (float)tick.Alpha);
        origin.Z += crouch.CameraOffset;
        var halfCanvas = (Vec2)canvas.Size * 0.5f;
        float projectedHeight = (perspective.Projection * new Vec4(0, LineHeightInBlocks, 0, 0)).Y * halfCanvas.Y;
        frame = new()
        {
            Origin = origin,
            ViewProjection = perspective.Projection * perspective.View,
            HalfCanvas = halfCanvas,
            ProjectedHeight = projectedHeight
        };
        return true;
    }

    public bool TryProject(Ent remote, float minHeight, out Vec2 point, out float height)
    {
        point = default;
        height = 0;

        if (!remote.IsLoaded || !remote.IsPlayer || remote.IsCrouching || !remote.Has<Vec3d, DimensionComponents.Position>())
            return false;

        var anchor = (Vec3)(interpolation.Position(remote) - frame.Origin).Swizzle();
        var fromCamera = anchor - camera.Offset;

        if (Vec3.Dot(fromCamera, fromCamera) > MaxDistanceInBlocks * MaxDistanceInBlocks)
            return false;

        anchor.Y += (float)remote.HitBox.Max.Z + 0.12f;
        var clip = frame.ViewProjection * new Vec4(anchor, 1);

        if (clip.W <= 0 || Math.Abs(clip.Z) > clip.W)
            return false;

        height = frame.ProjectedHeight / clip.W;

        if (height < minHeight)
            return false;

        point = frame.HalfCanvas * (new Vec2(clip.X, -clip.Y) / clip.W + Vec2.One);
        return true;
    }

    public bool IsVisible(Vec2 topLeft, Vec2 size) =>
        topLeft.X < canvas.Size.X &&
        topLeft.Y < canvas.Size.Y &&
        topLeft.X + size.X > 0 &&
        topLeft.Y + size.Y > 0;

    private struct ProjectionFrame
    {
        public Vec3d Origin;
        public Mat4 ViewProjection;
        public Vec2 HalfCanvas;
        public float ProjectedHeight;
    }
}
