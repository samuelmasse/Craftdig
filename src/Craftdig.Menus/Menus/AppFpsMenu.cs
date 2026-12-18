namespace Craftdig;

[App]
public class AppFpsMenu(RootText text, RootMetrics metrics, AppControls controls, AppStyle s)
{
    public void Create(EntMut root)
    {
        Node(root, out var label)
            .Mutate(s.Label)
            .AlignmentV(Alignment.Top | Alignment.Left)
            .IsDisabledV(true)
            .TextF(() => text.Format("{0} FPS", metrics.FrameWindow.Ticks))
            .TextAlignmentV(Alignment.Center)
            .ColorV((0.5f, 0.5f, 0.5f, 0.5f))
            .SizeV((s.ItemSpacing, s.ItemSpacing));

        Node(root).OnUpdateF(() =>
        {
            if (controls.ToggleFps.WasPressed)
                label.IsDisabledFV = !label.IsDisabledFV.Resolve();
        });
    }
}
