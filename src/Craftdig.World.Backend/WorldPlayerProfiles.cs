namespace Craftdig;

[World]
public class WorldPlayerProfiles(WorldEntArena arena, WorldEntIndex index, WorldPlayerFiles files)
{
    public string? Open(Guid id, out EntMutIdx profile, out byte[]? record)
    {
        record = null;
        if (index.TryGet(id, out profile))
            return profile.IsWorldPlayer ? null : $"world Ent ID {id} is already in use";

        if (index.Contains(id))
            return $"world player ID {id} is duplicated";

        if (files.Read(id, out var dimension, out record) is { } problem)
            return problem;

        profile = arena.Alloc(id).Mutate().IsWorldPlayer(true).Ent;
        if (dimension != default)
            profile.WorldDimension = dimension;

        return null;
    }
}
