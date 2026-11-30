namespace Craftdig;

[World]
public class WorldPlayerProfiles(WorldEntArena arena, WorldEntIndex index, WorldPlayerFiles files)
{
    private readonly Dictionary<Guid, EntPtrIdx> allocations = [];

    public string? Open(Guid id, out EntMutIdx profile, out byte[]? record)
    {
        record = null;

        if (index.TryGet(id, out profile))
            return profile.IsWorldPlayer ? null : $"world Ent ID {id} is already in use";

        if (index.Contains(id))
            return $"world player ID {id} is duplicated";

        if (files.Read(id, out var dimension, out record) is { } problem)
            return problem;

        var allocation = arena.Alloc(id);
        allocations.Add(id, allocation);
        profile = allocation.Mutate().IsWorldPlayer(true).Ent;

        if (dimension != default)
            profile.WorldDimension = dimension;

        return null;
    }

    public void Release(Guid id)
    {
        if (allocations.Remove(id, out var allocation))
            allocation.Dispose();
    }
}
