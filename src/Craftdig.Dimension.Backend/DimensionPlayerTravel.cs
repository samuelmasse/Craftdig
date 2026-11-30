namespace Craftdig;

[Dimension]
public class DimensionPlayerTravel(
    Log log,
    DimensionEnt dimension,
    DimensionArrivalLanding landing,
    DimensionPlayerIndex players,
    DimensionEntIndex index,
    DimensionEntStorage storage,
    DimensionPlayerRecords records,
    DimensionPlayerSpawn spawn)
{
    public bool ArrivalLoaded => landing.ArrivalLoaded;

    public bool TryFindLanding(EntMutIdx source, out Vec3d position)
    {
        if (landing.Find(source.HitBox) is { } found)
        {
            position = found;
            return true;
        }

        log.Warn("No safe arrival near {0} in {1}", dimension.Arrival, dimension.Name);
        position = default;
        return false;
    }

    public EntMutIdx CreateBody(EntMutIdx source, Vec3d position)
    {
        storage.EnsureLoaded(position.ToLoc().Xy.ToCloc().ToRloc());

        if (index.Contains(source.Id))
            throw new InvalidDataException($"Player ID {source.Id} is already in use in {dimension.Name}.");

        var profile = source.WorldPlayer;
        var player = players.Create(source.Id);
        player.IsLoading = true;
        player.WorldPlayer = profile;
        records.Copy(source, player);
        player.IsPlayer = true;
        player.Position = position;
        player.Velocity = default;
        spawn.Prepare(player);
        player.IsLoading = false;
        records.Commit(player);
        profile.WorldDimension = dimension;
        return player;
    }
}
