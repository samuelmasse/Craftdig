namespace Craftdig;

[Dimension]
public class DimensionEntIndex
{
    private readonly EntGuidIndex index = new();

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
