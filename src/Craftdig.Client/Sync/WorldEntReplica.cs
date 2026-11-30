namespace Craftdig;

public readonly record struct WorldEntReplica(
    EntMutIdx Ent,
    EntPtrIdx Allocation,
    bool IsOwner);
