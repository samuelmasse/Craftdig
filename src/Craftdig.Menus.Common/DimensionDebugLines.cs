namespace Craftdig;

[Dimension]
public class DimensionDebugLines(
    RootText text,
    WorldEntArena worldEntArena,
    WorldUniverse universe,
    DimensionEnt dimension,
    DimensionEntArena dimensionEntArena,
    DimensionSharedVertexBuffer svb)
{
    public void AddTo(List<Func<ReadOnlySpan<char>>> lines)
    {
        lines.Add(() => dimension.Name);
        lines.Add(() => text.Format("Time : {0}", universe.Time));
        lines.Add(() => text.Format("SVB: {0}", svb.Allocator.Used));
        lines.Add(() => text.Format("World Arena: {0}", worldEntArena.Allocated));
        lines.Add(() => text.Format("Dimension Arena: {0}", dimensionEntArena.Allocated));
    }
}
