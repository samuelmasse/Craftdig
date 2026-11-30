namespace Craftdig;

[Dimension]
public class DimensionEntDisposals
{
    private readonly Queue<DimensionEntDisposal> entries = [];

    public void Add(EntMutIdx ent, NetSocket? owner)
    {
        if (ent.Id == Guid.Empty)
            return;

        if (ent.SyncCloc == null && (owner == null || !ent.IsOwnerSyncPublished))
            return;

        entries.Enqueue(new(ent.Id, ent.SyncCloc, owner));
    }

    public bool TryTake(out DimensionEntDisposal entry) => entries.TryDequeue(out entry);
}
