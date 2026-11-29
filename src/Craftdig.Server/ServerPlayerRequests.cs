namespace Craftdig;

[Server]
public class ServerPlayerRequests(
    Log log,
    WorldDimensions dimensions,
    WorldPlayerProfiles profiles,
    ServerPlayerProfileIds profileIds,
    ServerDefaults defaults)
{
    public void Tick(ReadOnlySpan<NetSocket> sockets)
    {
        foreach (var socket in sockets)
        {
            var commands = socket.PlayerCommands;
            int count = commands.Count;
            while (count-- > 0 && socket.Connected && commands.TryPeek(out var command))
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
        if (command.Type == Commands.DimensionReady)
        {
            socket.AwaitingDimensionReady = false;
            return true;
        }

        // The client sends DimensionReady after it has stopped sending commands for the old view.
        if (socket.AwaitingDimensionReady)
            return true;
        if (command.Type == Commands.DevCycleDimension)
            return !defaults.EnableDevTravel || socket.PlayerSpawnPhase != PlayerSpawnPhase.Active || TryTravel(socket);

        if (socket.PlayerSpawnPhase != PlayerSpawnPhase.Active)
        {
            log.Warn("Socket {0} tried to perform a dimension action before activation", socket.Tag);
            socket.Disconnect();
            return true;
        }

        var dimension = socket.DimensionScope;
        switch (command.Type)
        {
            case Commands.MovePlayer:
                socket.SocketPlayer.PendingMovement!.Enqueue(command.Movement);
                break;
            case Commands.InventoryAction:
                dimension.Get<DimensionInventoryActions>().Apply(socket, command.Inventory);
                break;
            case Commands.ForgetChunk:
                dimension.Get<DimensionChunkStreamerRequester>().Forget(socket, command.Location.Xy);
                break;
            case Commands.ForgetSection:
                dimension.Get<DimensionSectionReminder>().Forget(socket, command.Location);
                break;
        }
        return true;
    }

    private bool TryJoin(NetSocket socket)
    {
        var id = profileIds.Get(socket.AuthenticatedUid!);
        if (profiles.Open(id, out var profile, out var record) is { } problem)
        {
            log.Error("Refusing to spawn player {0}: {1}", socket.Tag, problem);
            socket.Disconnect();
            return true;
        }

        var name = socket.IdentitySession == null ? Encoding.ASCII.GetBytes(socket.AuthenticatedUsername!) : null;
        return dimensions.ForPlayer(profile).Get<DimensionPlayerSpawner>().TrySpawn(socket, profile, record, name);
    }

    private bool TryTravel(NetSocket socket)
    {
        var source = socket.DimensionScope;
        var dimension = source.Get<DimensionEnt>();
        var next = dimension.NextDevDimension;
        if (next == default)
            return true;

        var target = dimensions.Get(next);
        if (!target.Get<DimensionPlayerTravel>().ArrivalLoaded)
            return false;

        if (dimensions.TryMovePlayer(socket.SocketPlayer.Id, dimension, next, out var player))
        {
            source.Get<DimensionSockets>().Remove(socket);
            target.Get<DimensionPlayerSpawner>().Prepare(socket, player);
        }
        return true;
    }
}
