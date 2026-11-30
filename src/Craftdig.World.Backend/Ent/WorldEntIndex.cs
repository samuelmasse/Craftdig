namespace Craftdig;

[World]
public class WorldEntIndex
{
    private readonly EntGuidIndex index = new();

    public EntMutIdx this[Guid id] => TryGet(id, out var ent) ? ent :
        throw new InvalidDataException($"World Ent ID {id} is missing or duplicated.");

    public bool Contains(Guid id) => index.Contains(id);
    public bool IsDuplicated(Guid id) => index.IsDuplicated(id);
    public bool TryGet(Guid id, out EntMutIdx ent) => index.TryGet(id, out ent);

    public void Update(EntMutIdx ent, in EntChange<Guid> change) => index.Update(ent, change.Before, change.After);

    public void Remove(EntMutIdx ent)
    {
        if (ent.Id != default)
            index.Remove(ent.Id, ent);
    }
}
