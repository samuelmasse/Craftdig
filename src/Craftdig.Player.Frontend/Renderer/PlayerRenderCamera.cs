namespace Craftdig;

[Player]
public class PlayerRenderCamera(
    WorldTick tick,
    PlayerPerspective perspective,
    PlayerCamera camera,
    PlayerEnt ent,
    PlayerCrouch crouch,
    PlayerViewBob viewBob)
{
    public Mat4 View => perspective.View;
    public Mat4 Projection => perspective.Projection;
    public Mat4 ViewProjection => perspective.Projection * perspective.View;

    public (Vec3d Origin, Vec2i Cloc, Frustum3 Frustum) Prepare(Vec2 canvas)
    {
        camera.ComputeVectors();
        perspective.ComputeMatrix(canvas, camera);
        viewBob.Apply(ref perspective.View);

        var frustum = Frustum3.CreateFromClipTransform(perspective.Projection * perspective.View);
        var pos = Vec3d.Lerp(ent.PrevPosition, ent.Position, (float)tick.Alpha);
        var cloc = pos.ToLoc().Xy.ToCloc();
        pos.Z += crouch.CameraOffset;
        return (pos.Swizzle(), cloc, frustum);
    }
}
