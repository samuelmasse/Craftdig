namespace Craftdig;

[World]
public class WorldEntReplicas(WorldEntArena worldArena)
{
    private readonly Dictionary<Guid, WorldEntReplica> replicasById = [];

    public WorldEntReplica this[Guid id] => replicasById[id];

    public bool Contains(Guid id) => replicasById.ContainsKey(id);

    public bool IsOwner(Guid id) => replicasById[id].IsOwner;

    public EntMutIdx Ent(Guid id) => replicasById[id].Ent;

    public void Create(Guid id, bool isOwner)
    {
        var allocation = worldArena.Alloc(id);
        EntMutIdx ent = allocation;
        ent.IsLoaded = true;
        replicasById.Add(id, new(ent, allocation, isOwner));
    }

    public void Delete(Guid id)
    {
        var replica = replicasById[id];
        replicasById.Remove(id);
        replica.Allocation.Dispose();
    }

    public void Clear()
    {
        foreach (var (_, replica) in replicasById)
            replica.Allocation.Dispose();

        replicasById.Clear();
    }
}
