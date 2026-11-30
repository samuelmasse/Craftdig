namespace Craftdig;

[Player]
public class PlayerDebugStateLines(
    RootText text,
    DimensionSelected selected,
    PlayerEnt ent,
    PlayerCamera camera)
{
    public void AddTo(List<Func<ReadOnlySpan<char>>> lines)
    {
        lines.Add(() => text.Format("Position: {0:F3}", ent.Position));
        lines.Add(() => text.Format("Velocity: {0:F3}", ent.Velocity));
        lines.Add(() => text.Format("Collision: {0}", ent.CollisionNormal));
        lines.Add(() => text.Format("Rotation: {0:F3}", camera.Rotation));
        lines.Add(() => text.Format("Selected Loc: {0}", selected[ent].GetValueOrDefault().Loc));
        lines.Add(() => text.Format("Selected Normal: {0}", selected[ent].GetValueOrDefault().Normal));
    }
}
