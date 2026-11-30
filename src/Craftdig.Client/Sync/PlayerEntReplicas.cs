namespace Craftdig;

[Player]
public class PlayerEntReplicas(
    WorldIdentityCache identityCache,
    DimensionEntArena dimensionArena,
    DimensionChunks chunks,
    PlayerEnt player)
{
    private readonly Dictionary<Guid, PlayerEntReplica> replicasById = [];
    private readonly Dictionary<Vec2i, HashSet<Guid>> replicaIdsByChunk = [];
    private bool ownerReady;

    public bool OwnerReady => ownerReady;
    public PlayerEntReplica this[Guid id] => replicasById[id];

    public bool Contains(Guid id) => replicasById.ContainsKey(id);

    public bool IsOwner(Guid id) => replicasById[id].IsOwner;

    public EntMutIdx Ent(Guid id) => replicasById[id].Ent;

    public void Create(Guid id, bool isOwner)
    {
        var replica = isOwner
            ? BindOwnedDimensionReplica(id)
            : AllocateRemoteDimensionReplica(id);
        replicasById.Add(id, replica);
    }

    public void Clear()
    {
        foreach (var (id, replica) in replicasById)
            Release(id, replica);

        replicasById.Clear();
        replicaIdsByChunk.Clear();
        ownerReady = false;
    }

    public void Delete(Guid id)
    {
        var replica = replicasById[id];
        replicasById.Remove(id);

        if (replica.Chunk != null)
            RemoveFromChunk(replica.Chunk.Value, id);

        Release(id, replica);
    }

    public void MarkOwnerReady(EntMutIdx ent)
    {
        SetLoaded(ent, true);
        ownerReady = true;
    }

    public void UpdatePlayerObservation(Guid id, ref PlayerEntReplica replica)
    {
        bool isPlayer = replica.Ent.IsPlayer;

        if (isPlayer == replica.IsObservedPlayer)
            return;

        if (isPlayer)
            identityCache.ObservePlayerEnt(id);
        else identityCache.ForgetPlayerEnt(id);

        replica.IsObservedPlayer = isPlayer;
        replicasById[id] = replica;
    }

    public void UpdateRemoteChunkMembership(Guid id, ref PlayerEntReplica replica)
    {
        // Chunk membership follows the authoritative position, not its interpolated visual
        // position, so streaming and lifetime decisions agree with the server immediately.
        Vec2i? currentChunk = replica.Ent.Has<Vec3d, DimensionComponents.Position>()
            ? replica.Ent.Position.ToLoc().Xy.ToCloc()
            : null;

        if (replica.Chunk != currentChunk)
        {
            if (replica.Chunk != null)
                RemoveFromChunk(replica.Chunk.Value, id);

            if (currentChunk != null)
                AddToChunk(currentChunk.Value, id);

            replica.Chunk = currentChunk;
        }

        bool chunkLoaded = currentChunk != null &&
            chunks.TryGet(currentChunk.Value, out var chunk) &&
            chunk.IsLoaded;
        SetLoaded(replica.Ent, chunkLoaded);
        replicasById[id] = replica;
    }

    public void ChunkLoaded(Vec2i chunk) => SetChunkLoaded(chunk, true);

    public void ChunkUnloaded(Vec2i chunk) => SetChunkLoaded(chunk, false);

    private void Release(Guid id, PlayerEntReplica replica)
    {
        if (replica.IsObservedPlayer)
            identityCache.ForgetPlayerEnt(id);

        if (replica.IsBoundToPlayer)
        {
            // The player scope owns PlayerEnt; Ent synchronization only borrowed it.
            SetLoaded(replica.Ent, false);
        }
        else replica.Allocation.Dispose();
    }

    private PlayerEntReplica BindOwnedDimensionReplica(Guid id)
    {
        // Player systems already hold the injected PlayerEnt. Bind the server's persistent Id
        // to that Ent instead of allocating a second player no other player system uses.
        EntMutIdx ent = player;
        ent.Id = id;
        return new(ent, default, true, true);
    }

    private PlayerEntReplica AllocateRemoteDimensionReplica(Guid id)
    {
        var allocation = dimensionArena.Alloc(id);
        EntMutIdx ent = allocation;
        ent.IsRemote = true;
        return new(ent, allocation, false, false);
    }

    private void SetChunkLoaded(Vec2i chunk, bool loaded)
    {
        if (!replicaIdsByChunk.TryGetValue(chunk, out var ids))
            return;

        foreach (Guid id in ids)
            SetLoaded(replicasById[id].Ent, loaded);
    }

    private void AddToChunk(Vec2i chunk, Guid id)
    {
        if (!replicaIdsByChunk.TryGetValue(chunk, out var ids))
        {
            ids = [];
            replicaIdsByChunk.Add(chunk, ids);
        }

        ids.Add(id);
    }

    private void RemoveFromChunk(Vec2i chunk, Guid id)
    {
        var ids = replicaIdsByChunk[chunk];
        ids.Remove(id);

        if (ids.Count == 0)
            replicaIdsByChunk.Remove(chunk);
    }

    private static void SetLoaded(EntMutIdx ent, bool loaded)
    {
        if (ent.IsLoaded != loaded)
            ent.IsLoaded = loaded;
    }
}
