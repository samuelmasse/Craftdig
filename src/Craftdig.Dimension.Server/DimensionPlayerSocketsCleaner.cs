namespace Craftdig;

[Dimension]
public class DimensionPlayerSocketsCleaner(
    Log log,
    WorldPlayerProfiles profiles,
    WorldPlayerSockets worldSockets,
    DimensionInventoryBackend inventory,
    DimensionPlayerRecords records,
    DimensionPlayerIndex playerIndex,
    DimensionSockets sockets)
{
    private readonly List<NetSocket> remove = [];

    public void Tick()
    {
        foreach (var ns in sockets.Span)
        {
            if (!ns.Connected)
                remove.Add(ns);
        }

        foreach (var ns in remove)
        {
            var worldState = ns.WorldState;
            var dimState = ns.DimensionState;
            var worldPlayer = worldState.WorldPlayer;
            var player = dimState.Player;
            var tag = worldPlayer.Tag;

            inventory.Close(player);
            player.IsSeer = false;
            player.IsLoaded = false;
            player.IsSpawnReserved = false;
            player.PendingMovement = null;
            player.PendingMovementWait = 0;
            player.Movement = default;
            player.Construction = default;

            records.Commit(player);

            dimState.SpawnPhase = PlayerSpawnPhase.None;
            dimState.TerrainLoadCenter = default;
            dimState.TerrainLoadSideLength = 0;
            dimState.StreamedChunks.Clear();
            dimState.Player = default;

            worldSockets.Remove(ns);
            sockets.Remove(ns);

            playerIndex.Release(player.Id);
            profiles.Release(worldPlayer.Id);
            worldState.WorldPlayer = default;

            log.Info("Player {0} left", tag);
        }

        remove.Clear();
    }
}
