namespace Craftdig;

[Module]
public class ModuleEntsMut : IEntMutableArena, IDisposable
{
    private readonly EntArena arena = new();
    private readonly Dictionary<string, EntMut> named = [];
    private readonly List<Ent> ordered = [];

    public bool IsAlive => arena.IsAlive;
    public int Allocated => arena.Allocated;
    public EntEnumerable Ents => arena.Ents;
    public ReadOnlySpan<Ent> Span => CollectionsMarshal.AsSpan(ordered);
    public EntMut this[string name] => named[name];

    public bool Contains(string name) => named.ContainsKey(name);

    public bool TryMutate(Ent ent, IEntMutator mutator) => arena.TryMutate(ent, mutator);

    public bool TryDispose(Ent ent) => false;

    public EntMut GetOrAdd(string name)
    {
        if (named.TryGetValue(name, out var existing))
            return existing;

        var ent = arena.Alloc();
        ent.ModuleName = name;
        ent.RuntimeIndex = ordered.Count + 1;
        named.Add(name, ent);
        ordered.Add(ent);
        return ent;
    }

    public void Dispose()
    {
        ordered.Clear();
        named.Clear();
        arena.Dispose();
    }
}
