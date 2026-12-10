namespace Craftdig;

[Dimension]
[DebuggerTypeProxy(typeof(EntDebugView))]
public class DimensionEnt(Ent ent) : IEntRead
{
    private readonly Ent ent = ent;

    public static implicit operator Ent(DimensionEnt a) => a.ent;

    public EntHandle Handle => ent.Handle;

    /// <inheritdoc />
    public bool IsAlive => ent.IsAlive;
    public bool Has<T, N>() => ent.Has<T, N>();
    public T? Get<T, N>() => ent.Get<T, N>();

    /// <inheritdoc />
    public T? GetArchetypal<T, N, A>() => ent.GetArchetypal<T, N, A>();

    /// <inheritdoc />
    public bool HasArchetypal<T, N, A>() => ent.HasArchetypal<T, N, A>();

    /// <inheritdoc />
    public void Visit(IEntVisitor visitor) => ent.Visit(visitor);

    public override string ToString() => ent.ToString();
}
