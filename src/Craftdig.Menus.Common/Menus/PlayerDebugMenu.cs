namespace Craftdig;

[Player]
public class PlayerDebugMenu(
    AppControls controls,
    AppStyle s,
    DimensionDebugLines dimensionLines,
    PlayerDebugFrameLines frameLines,
    PlayerDebugStateLines stateLines)
{
    public void Create(EntMut root)
    {
        var lines = new List<Func<ReadOnlySpan<char>>>();
        frameLines.AddTo(lines);
        stateLines.AddTo(lines);
        dimensionLines.AddTo(lines);

        Node(root, out var list)
            .IsDisabledV(true)
            .SizeInnerMaxRelativeV(s.Horizontal)
            .SizeInnerSumRelativeV(s.Vertical)
            .InnerLayoutV(InnerLayout.VerticalList);
        {
            foreach (var line in lines)
            {
                Node(list)
                    .Mutate(s.Label)
                    .ColorV((0.5f, 0.5f, 0.5f, 0.5f))
                    .TextF(line);
            }
        }

        Node(root)
            .OnUpdateF(() =>
            {
                if (controls.ToggleDebugInfo.WasPressed)
                    list.IsDisabledFV = !list.IsDisabledFV.Resolve();
            });
    }
}
