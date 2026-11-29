namespace Craftdig;

[Dimension]
public class DimensionPlayerSpawner(
    Log log,
    DimensionPlayerBodies bodies,
    WorldIndicesWrapper indicesWrapper,
    WorldModuleIndices indices,
    WorldPlayerSockets playerSockets,
    WorldPlayerSlots playerSlots,
    DimensionScope scope,
    DimensionEnt dimension,
    DimensionPlayerSpawn spawn,
    DimensionSockets sockets)
{
    public bool TrySpawn(NetSocket ns, EntMutIdx worldPlayer, byte[]? record, byte[]? developmentName)
    {
        if (!ns.Connected)
            return true;

        if (ns.SocketWorldPlayer != default)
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
            if (HasConnectedSession(worldPlayer))
            {
                log.Warn("Player ID {0} tried to connect more than once", worldPlayer.Id);
                ns.Disconnect();
                return true;
            }

            return false;
        }

        ns.SocketWorldPlayer = worldPlayer;
        ns.SocketDevelopmentName = developmentName;
        worldPlayer.Tag = ns.Tag;

        ns.Send<WorldIndicesUpdateCommand, byte>(indicesWrapper.Wrap());
        ns.PlayerSlot = playerSlots.Take();
        playerSockets.Add(ns);
        Prepare(ns, player);
        return true;
    }

    private bool HasConnectedSession(EntMutIdx worldPlayer)
    {
        foreach (var socket in playerSockets.Span)
        {
            if (socket.Connected && socket.SocketWorldPlayer == worldPlayer)
                return true;
        }

        return false;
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
        player.Drop = default;
        player.PendingMovement = [];
        player.PendingMovementWait = 0;
        ns.LastInventoryActionSequence = 0;
        ns.LastInventoryActionStatus = default;
        ns.LastInventoryActionRevision = player.InventoryRevision;

        player.IsSpawnReserved = true;
        ns.SocketPlayer = player;
        ns.DimensionScope = scope;
        ns.IsWorldSyncReady = false;
        ns.AwaitingDimensionReady = true;
        ns.CrouchHeld = false;
        ns.SocketForgottenSections?.Clear();
        ns.SocketForgottenSectionQueue?.Clear();
        ns.PlayerSpawnPhase = PlayerSpawnPhase.LoadingTerrain;
        ns.TerrainLoadCenter = player.Position.ToLoc().Xy.ToCloc();
        ns.TerrainLoadSideLength = terrainSideLength;
        ns.SocketStreamedChunks = [];

        sockets.Add(ns);
        player.IsLoaded = false;
        ns.Send(new BeginTerrainLoadCommand
        {
            DimensionIndex = indices[dimension],
            CenterCloc = ns.TerrainLoadCenter,
            SideLength = ns.TerrainLoadSideLength,
        });
    }

    public void Activate(NetSocket ns)
    {
        if (!ns.Connected || ns.PlayerSpawnPhase != PlayerSpawnPhase.LoadingTerrain)
            return;

        ns.PlayerSpawnPhase = PlayerSpawnPhase.Active;
        var player = ns.SocketPlayer;
        player.IsLoaded = true;
        log.Info("Player {0} finished loading terrain and spawned", ns.Tag);
    }
}
