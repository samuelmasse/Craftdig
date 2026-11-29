namespace Craftdig;

[Dimension]
public class DimensionSingleplayerFindPlayerAction(
    WorldEntArena worldEntArena,
    WorldEntRegionStates worldEntRegionStates,
    DimensionEntRegionStates dimensionEntRegionStates,
    DimensionPlayerSpawn spawn,
    DimensionPlayerIndex playerIndex,
    DimensionEntArena dimensionEntArena)
{
    public EntMutIdx Run()
    {
        var player = FindOrCreate();
        spawn.Prepare(player);
        player.IsLoaded = true;
        return player;
    }

    private EntMutIdx FindOrCreate()
    {
        var worldEntRegion = worldEntRegionStates[default];
        var existingPlayer = worldEntRegion.Ents.FirstOrDefault(x => x.IsWorldPlayer);

        if (existingPlayer != default)
        {
            var rloc = existingPlayer.WorldPosition.ToLoc().Xy.ToCloc().ToRloc();
            dimensionEntRegionStates.EnsureLoaded(rloc);
            return playerIndex[existingPlayer.Id];
        }

        var worldPlayer = worldEntArena.Alloc().Mutate()
            .IsWorldPlayer(true)
            .Ent;
        var player = dimensionEntArena.Alloc(worldPlayer.Id).Mutate()
            .WorldPlayer(worldPlayer)
            .Ent;
        spawn.Initialize(player);
        return player;
    }
}
