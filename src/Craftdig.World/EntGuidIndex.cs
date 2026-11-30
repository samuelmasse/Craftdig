namespace Craftdig;

public class EntGuidIndex
{
    private readonly Dictionary<Guid, EntMutIdx> dict = [];
    private readonly Dictionary<Guid, List<EntMutIdx>> collisions = [];

    public bool Contains(Guid id) => dict.ContainsKey(id);
    public bool IsDuplicated(Guid id) => collisions.ContainsKey(id);

    public bool TryGet(Guid id, out EntMutIdx ent)
    {
        if (collisions.ContainsKey(id))
        {
            ent = default;
            return false;
        }

        return dict.TryGetValue(id, out ent);
    }

    public void Update(EntMutIdx ent, Guid before, Guid after)
    {
        if (before == after)
            return;

        if (before != default)
            Remove(before, ent);

        if (after != default)
            Add(after, ent);
    }

    public void Add(Guid id, EntMutIdx ent)
    {
        if (dict.TryAdd(id, ent) || dict[id] == ent)
            return;

        if (!collisions.TryGetValue(id, out var entries))
        {
            entries = [dict[id]];
            collisions.Add(id, entries);
        }

        entries.Add(ent);
    }

    public void Remove(Guid id, EntMutIdx ent)
    {
        if (collisions.TryGetValue(id, out var entries))
        {
            entries.Remove(ent);

            if (entries.Count > 1)
                return;

            collisions.Remove(id);

            if (entries.Count == 1)
                dict[id] = entries[0];
            else dict.Remove(id);

            return;
        }

        if (dict.TryGetValue(id, out var existing) && existing == ent)
            dict.Remove(id);
    }
}
