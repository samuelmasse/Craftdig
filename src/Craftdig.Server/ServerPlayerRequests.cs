namespace Craftdig;

[Server]
public class ServerPlayerRequests(
    Log log,
    WorldDimensions dimensions,
    WorldPlayerProfiles profiles,
    ServerPlayerProfileIds profileIds,
    ServerDefaults defaults)
{
    private const int MaxCommandsPerTick = 32;

    public void Tick(ReadOnlySpan<NetSocket> sockets)
    {
        foreach (var socket in sockets)
        {
            var commands = socket.ServerState.PlayerCommands;
            int remaining = Math.Min(commands.Count, MaxCommandsPerTick);

            while (remaining-- > 0 && socket.Connected && commands.TryPeek(out var command))
            {
                // Joining or traveling can wait for another tick without blocking other players.
                if (!TryApply(socket, command))
                    break;

                commands.TryDequeue(out _);
            }
        }
    }

    private bool TryApply(NetSocket socket, ServerPlayerCommand command)
    {
        if (command.Type == Commands.SpawnPlayer)
            return TryJoin(socket);

        var dimState = socket.DimensionState;

        if (command.Type == Commands.DimensionReady)
        {
            dimState.AwaitingDimensionReady = false;
            return true;
        }

        // The client sends DimensionReady after it has stopped sending commands for the old view.
        if (dimState.AwaitingDimensionReady)
            return true;

        if (command.Type == Commands.DevCycleDimension)
            return !defaults.EnableDevTravel || dimState.SpawnPhase != PlayerSpawnPhase.Active ||
                !dimState.Player.IsCreativePlayer || TryTravel(socket);

        if (dimState.SpawnPhase != PlayerSpawnPhase.Active)
        {
            log.Warn("Socket {0} tried to perform a dimension action before activation", socket.Tag);
            socket.Disconnect();
            return true;
        }

        var dimension = socket.WorldState.DimensionScope!;

        switch (command.Type)
        {
            case Commands.MovePlayer:
                dimState.Player.PendingMovement!.Enqueue(command.Movement);
                break;
            case Commands.InventoryAction:
                dimension.Get<DimensionInventoryActions>().Apply(socket, command.Inventory);
                break;
            case Commands.ForgetChunk:
                dimension.Get<DimensionChunkStreamerRequester>().Forget(socket, command.ChunkLocation);
                break;
        }

        return true;
    }

    private bool TryJoin(NetSocket socket)
    {
        var serverState = socket.ServerState;
        var id = profileIds.Get(serverState.AuthenticatedUid!);

        if (profiles.Open(id, out var profile, out var record) is { } problem)
        {
            log.Error("Refusing to spawn player {0}: {1}", socket.Tag, problem);
            socket.Disconnect();
            return true;
        }

        var name = serverState.IdentitySession == null ? Encoding.ASCII.GetBytes(serverState.AuthenticatedUsername!) : null;
        return dimensions.ForPlayer(profile).Get<DimensionPlayerSpawner>().TrySpawn(socket, profile, record, name);
    }

    private bool TryTravel(NetSocket socket)
    {
        var source = socket.WorldState.DimensionScope!;
        var dimension = source.Get<DimensionEnt>();
        var next = dimension.NextDevDimension;

        if (next == default)
            return true;

        var target = dimensions.Get(next);

        if (!target.Get<DimensionPlayerTravel>().ArrivalLoaded)
            return false;

        if (dimensions.TryMovePlayer(socket.DimensionState.Player.Id, dimension, next, out var player))
        {
            source.Get<DimensionSockets>().Remove(socket);
            target.Get<DimensionPlayerSpawner>().Prepare(socket, player);
        }

        return true;
    }
}
