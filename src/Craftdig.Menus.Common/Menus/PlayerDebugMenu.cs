namespace Craftdig;

[Player]
public class PlayerDebugMenu(
    RootGl gl,
    RootText text,
    RootMetrics metrics,
    RootKeyboard keyboard,
    AppStyle s,
    WorldEntArena worldEntArena,
    WorldUniverse universe,
    DimensionSharedVertexBuffer svb,
    DimensionSelected selected,
    DimensionEnt dimension,
    DimensionEntArena dimensionEntArena,
    PlayerMetrics playerMetrics,
    PlayerEnt ent,
    PlayerCamera camera)
{
    public void Create(EntMut root)
    {
        gl.GetString(GlStringName.Renderer, out var gpu);

        List<Func<ReadOnlySpan<char>>> lines =
        [
            () => text.Format("Frame: {0}. {1:F3} ms ({2} FPS)",
                metrics.Frame.Ticks, metrics.FrameWindow.Average, metrics.FrameWindow.Ticks),
            () => text.Format("GPU: {0}", gpu),
            () => dimension.Name,
            () => text.Format("Time : {0}", universe.Time),
            () => text.Format("Position: {0:F3}", ent.Position),
            () => text.Format("Velocity: {0:F3}", ent.Velocity),
            () => text.Format("Collision: {0}", ent.CollisionNormal),
            () => text.Format("Rotation: {0:F3}", camera.Rotation),
            () => text.Format("Spike: {0}", metrics.Frame.Max),
            () => text.Format("Tick: {0}", playerMetrics.TickMetric.Value.Max),
            () => text.Format("Render: {0}", playerMetrics.RenderMetric.Value.Max),
            () => text.Format("Buffers: {0}", gl.BufferUsage),
            () => text.Format("Selected Loc: {0}", selected[ent].GetValueOrDefault().Loc),
            () => text.Format("Selected Normal: {0}", selected[ent].GetValueOrDefault().Normal),
            () => text.Format("TPS: {0}", playerMetrics.TickMetricWindow.Value.Ticks),
            () => text.Format("SVB: {0}", svb.Allocator.Used),
            () => text.Format("World Arena: {0}", worldEntArena.Allocated),
            () => text.Format("Dimension Arena: {0}", dimensionEntArena.Allocated),
        ];

        Node(root, out var list)
            .IsDisabledV(true)
            .SizeInnerMaxRelativeV(s.Horizontal)
            .SizeInnerSumRelativeV(s.Vertical)
            .InnerLayoutV(InnerLayout.VerticalList);
        {
            lines.ForEach(x => Node(list)
                .Mutate(s.Label)
                .ColorV((0.5f, 0.5f, 0.5f, 0.5f))
                .TextF(x));
        }

        Node(root).OnUpdateF(() =>
        {
            if (keyboard.IsKeyPressed(Keys.F3))
                list.IsDisabledFV = !list.IsDisabledFV.Resolve();
        });
    }
}
