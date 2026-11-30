namespace Craftdig;

[Player]
public class PlayerRenderer(
    PlayerMetrics metrics,
    PlayerRenderCamera camera,
    PlayerBlockPass blockPass,
    PlayerTerrainRenderer terrain,
    PlayerRigidRenderer rigidRenderer,
    PlayerSelectionOutline outline)
{
    public void Render(Vec2 canvas, BlockSelection? selection)
    {
        var (origin, cloc, frustum) = camera.Prepare(canvas);
        blockPass.Begin(canvas, camera.View, camera.Projection);

        metrics.RenderMetric.Start();
        blockPass.BeginTerrain();
        var visibleChunks = terrain.CollectVisibleChunks(cloc, origin, frustum);
        terrain.DrawSections(visibleChunks, origin, frustum);

        foreach (var chunk in visibleChunks)
            rigidRenderer.Mesh(chunk, origin);

        rigidRenderer.MeshBlockParticles(origin);

        blockPass.EndTerrain();
        rigidRenderer.Render();
        metrics.RenderMetric.End();

        blockPass.EndBlockPass();

        if (selection is { } hit)
            outline.Render((Vec3)(hit.Loc.Swizzle() - origin), hit.Bounds, camera.ViewProjection, canvas);

        blockPass.EndFrame();
    }
}
