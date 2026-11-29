namespace Craftdig;

public class ValueChanges<T>
{
    private readonly HashSet<Vec3i> locations = [];
    private readonly List<ValueChange<T>> changes = [];

    public ReadOnlySpan<ValueChange<T>> Span => CollectionsMarshal.AsSpan(changes);

    public void Add(Vec3i loc, T prev)
    {
        if (locations.Add(loc))
            changes.Add(new(loc, prev));
    }

    public void Clear()
    {
        locations.Clear();
        changes.Clear();
    }
}
