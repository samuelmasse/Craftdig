namespace Craftdig;

[Module]
public class ModuleEnts(ModuleEntsMut ents) : IEnumerable<Ent>
{
    public ReadOnlySpan<Ent> Span => ents.Span;
    public Ent this[string name] => ents[name];
    public Ent this[int runtimeIndex] => Span[runtimeIndex - 1];
    public bool Contains(string name) => ents.Contains(name);

    public IEnumerator<Ent> GetEnumerator()
    {
        for (var i = 0; i < Span.Length; i++)
            yield return Span[i];
    }

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}
