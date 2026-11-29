namespace Craftdig;

[Dimension]
public class DimensionSingleplayerFindPlayerAction(
    WorldEntArena worldEntArena,
    DimensionEntRegionStates dimensionEntRegionStates,
    DimensionPlayerSpawn spawn,
    DimensionPlayerIndex playerIndex)
{
    public EntMutIdx Run(EntMutIdx profile)
    {
        var player = FindOrCreate(profile);
        spawn.Prepare(player);
        return player;
    }

    private EntMutIdx FindOrCreate(EntMutIdx existingPlayer)
    {
        if (existingPlayer != default)
        {
            var rloc = existingPlayer.WorldPosition.ToLoc().Xy.ToCloc().ToRloc();
            dimensionEntRegionStates.EnsureLoaded(rloc);
            return playerIndex[existingPlayer.Id];
        }

        var worldPlayer = worldEntArena.Alloc().Mutate()
            .IsWorldPlayer(true)
            .Ent;
        var player = playerIndex.Create(worldPlayer.Id).Mutate()
            .WorldPlayer(worldPlayer)
            .Ent;
        spawn.Initialize(player);
        return player;
    }
}
