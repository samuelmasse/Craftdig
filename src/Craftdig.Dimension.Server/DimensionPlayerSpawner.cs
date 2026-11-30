namespace Craftdig;

[Dimension]
public class DimensionPlayerSpawner(
    Log log,
    WorldModuleIndices indices,
    WorldPlayerSessionJoiner joiner,
    DimensionScope scope,
    DimensionEnt dimension,
    DimensionPlayerBodies bodies,
    DimensionPlayerSpawn spawn,
    DimensionSockets sockets)
{
    public bool TrySpawn(NetSocket ns, EntMutIdx worldPlayer, byte[]? record, byte[]? developmentName)
    {
        if (!ns.Connected)
            return true;

        if (ns.WorldState.WorldPlayer != default)
        {
            log.Warn("Player {0} tried to spawn again", ns.Tag);
            ns.Disconnect();
            return true;
        }

        if (bodies.Open(worldPlayer, record, out var player) is { } conflict)
        {
            log.Error("Refusing to spawn player {0}: {1}", ns.Tag, conflict);
            ns.Disconnect();
            return true;
        }

        if (player.IsLoaded || player.IsSpawnReserved)
        {
            if (joiner.HasConnectedSession(worldPlayer))
            {
                log.Warn("Player ID {0} tried to connect more than once", worldPlayer.Id);
                ns.Disconnect();
                return true;
            }

            return false;
        }

        joiner.Attach(ns, worldPlayer, developmentName);
        Prepare(ns, player);
        return true;
    }

    public void Prepare(NetSocket ns, EntMutIdx player)
    {
        const byte terrainSideLength = 5;

        log.Info("Player {0} is loading terrain", ns.Tag);

        if (player.LookAt == default)
            player.LookAt = (0, -1, 0);

        player.Tag = ns.Tag;
        spawn.Prepare(player);
        player.CollisionNormal = default;
        player.Movement = default;
        player.Construction = default;
        player.PendingMovement = [];
        player.PendingMovementWait = 0;

        var worldState = ns.WorldState;
        worldState.DimensionScope = scope;
        worldState.LastInventoryActionSequence = 0;
        worldState.LastInventoryActionStatus = default;
        worldState.LastInventoryActionRevision = player.InventoryRevision;

        var dimState = ns.DimensionState;
        dimState.Player = player;
        dimState.AwaitingDimensionReady = true;
        dimState.CrouchHeld = false;
        dimState.SpawnPhase = PlayerSpawnPhase.LoadingTerrain;
        dimState.TerrainLoadCenter = player.Position.ToLoc().Xy.ToCloc();
        dimState.TerrainLoadSideLength = terrainSideLength;
        dimState.StreamedChunks.Clear();

        player.IsSpawnReserved = true;
        sockets.Add(ns);
        player.IsLoaded = false;

        ns.Send(new BeginTerrainLoadCommand
        {
            DimensionIndex = indices[dimension],
            CenterCloc = dimState.TerrainLoadCenter,
            SideLength = dimState.TerrainLoadSideLength,
        });
    }

    public void Activate(NetSocket ns)
    {
        var dimState = ns.DimensionState;

        if (!ns.Connected || dimState.SpawnPhase != PlayerSpawnPhase.LoadingTerrain)
            return;

        dimState.SpawnPhase = PlayerSpawnPhase.Active;
        var player = dimState.Player;
        player.IsLoaded = true;
        log.Info("Player {0} finished loading terrain and spawned", ns.Tag);
    }
}
