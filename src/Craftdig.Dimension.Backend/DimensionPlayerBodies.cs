namespace Craftdig;

[Dimension]
public class DimensionPlayerBodies(
    DimensionEnt dimension,
    DimensionPlayerIndex players,
    DimensionEntIndex index,
    DimensionPlayerRecords records,
    DimensionPlayerSpawn spawn)
{
    public string? Open(EntMutIdx profile, byte[]? record, out EntMutIdx player)
    {
        if (players.TryGet(profile.Id, out player))
            return null;

        if (index.Contains(profile.Id))
            return $"player ID {profile.Id} collides with a dimension Ent";

        if (record != null && records.Validate(record) is { } problem)
            return $"invalid record for player {profile.Id}: {problem}";

        if (record == null && profile.WorldDimension != default)
            return $"missing saved body for player {profile.Id}";

        player = players.Create(profile.Id);

        if (record == null)
        {
            player.IsLoading = true;
            player.WorldPlayer = profile;
            spawn.Initialize(player);
            player.IsLoading = false;
            records.Commit(player);
        }
        else
        {
            records.Restore(player, record);
            player.NeedsCraftRecovery = true;
            player.IsPlayer = true;
            player.WorldPlayer = profile;
        }

        profile.WorldDimension = dimension;
        return null;
    }
}
