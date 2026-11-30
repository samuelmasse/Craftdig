namespace Craftdig;

[Dimension]
public class DimensionPlayerIndex(DimensionEntArena arena)
{
    private readonly Dictionary<EntMutIdx, EntPtrIdx> allocations = [];
    private readonly EntGuidIndex index = new();

    public EntMutIdx this[Guid id] => TryGet(id, out var ent) ? ent :
        throw new InvalidDataException($"Dimension player ID {id} is missing or duplicated.");

    public EntMutIdx Create(Guid id)
    {
        var body = arena.Alloc(id);
        allocations.Add(body, body);
        return body;
    }

    public void Release(Guid id) => allocations[this[id]].Dispose();

    public bool TryGet(Guid id, out EntMutIdx ent) => index.TryGet(id, out ent);

    public void UpdateId(EntMutIdx ent, in EntChange<Guid> change)
    {
        if (ent.IsPlayer)
            index.Update(ent, change.Before, change.After);
    }

    public void UpdatePlayer(EntMutIdx ent, in EntChange<bool> change) =>
        index.Update(ent, change.Before ? ent.Id : Guid.Empty, change.After ? ent.Id : Guid.Empty);

    public void Remove(EntMutIdx ent)
    {
        if (ent.IsPlayer && ent.Id != Guid.Empty)
            index.Remove(ent.Id, ent);
    }

    public void Untrack(EntMutIdx ent) => allocations.Remove(ent);
}
