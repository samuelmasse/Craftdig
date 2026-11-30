namespace Craftdig;

[Player]
public class PlayerDebugFrameLines(
    RootGl gl,
    RootText text,
    RootMetrics metrics,
    PlayerMetrics playerMetrics)
{
    public void AddTo(List<Func<ReadOnlySpan<char>>> lines)
    {
        gl.GetString(GlStringName.Renderer, out var gpu);
        lines.Add(() => text.Format(
            "Frame: {0}. {1:F3} ms ({2} FPS)",
            metrics.Frame.Ticks,
            metrics.FrameWindow.Average,
            metrics.FrameWindow.Ticks));
        lines.Add(() => text.Format("GPU: {0}", gpu));
        lines.Add(() => text.Format("Spike: {0}", metrics.Frame.Max));
        lines.Add(() => text.Format("Tick: {0}", playerMetrics.TickMetric.Value.Max));
        lines.Add(() => text.Format("Render: {0}", playerMetrics.RenderMetric.Value.Max));
        lines.Add(() => text.Format("Buffers: {0}", gl.BufferUsage));
        lines.Add(() => text.Format("TPS: {0}", playerMetrics.TickMetricWindow.Value.Ticks));
    }
}
