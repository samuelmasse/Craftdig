namespace Craftdig;

[Player]
public class PlayerViewModelSetup(
    DimensionLights lights,
    PlayerEnt ent,
    PlayerViewBob viewBob,
    PlayerViewModelCamera camera,
    PlayerViewModelPerspective perspective,
    PlayerViewModelAnimation animation,
    PlayerViewModelMesher mesher)
{
    public int MaxVertices => mesher.MaxVertices;
    public Mat4 View => perspective.View;
    public Mat4 Projection => perspective.Projection;

    public int Mesh(Span<BlockVertex> vertices)
    {
        var levels = lights.Get(ent.Position.ToLoc());
        return mesher.Mesh(
            vertices,
            animation.Pose,
            animation.DisplayedItem,
            levels.Sky / (float)LightLevel.Max,
            levels.Block / (float)LightLevel.Max);
    }

    public void PrepareCamera(Vec2 canvas)
    {
        perspective.ComputeMatrix(canvas, camera);
        viewBob.Apply(ref perspective.View);
    }
}
