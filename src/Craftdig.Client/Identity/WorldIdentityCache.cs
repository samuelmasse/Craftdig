namespace Craftdig;

[World]
public class WorldIdentityCache
{
    private readonly Lock entGate = new();
    private readonly HashSet<Guid> playerEnts = [];
    private ImmutableDictionary<Guid, string?> onlinePlayers = [];
    private IReadOnlyDictionary<Guid, PlayerIdentitySnapshot> players =
        FrozenDictionary<Guid, PlayerIdentitySnapshot>.Empty;
    private int playerListOpen;

    public IReadOnlyDictionary<Guid, PlayerIdentitySnapshot> Players => Volatile.Read(ref players);
    public IReadOnlyDictionary<Guid, string?> OnlinePlayers => Volatile.Read(ref onlinePlayers);
    public bool IsPlayerListOpen => Volatile.Read(ref playerListOpen) != 0;

    public bool TryGet(Guid playerId, [NotNullWhen(true)] out PlayerIdentitySnapshot? snapshot) =>
        Players.TryGetValue(playerId, out snapshot);

    // Membership messages run on the ordered connection loop. The verifier reads one snapshot per publication.
    public void PlayerJoined(PlayerJoinedCommand command, ReadOnlySpan<byte> name)
    {
        var id = command.PlayerId;
        var developmentName = DevelopmentPlayerName.Decode(name);

        if (id == Guid.Empty || (!name.IsEmpty && developmentName == null))
            throw new InvalidDataException("Invalid roster member.");

        if (onlinePlayers.Count >= ProtocolLimits.MaxPresencePlayers || onlinePlayers.ContainsKey(id))
            throw new InvalidDataException("Duplicate roster member or roster limit exceeded.");

        Volatile.Write(ref onlinePlayers, onlinePlayers.Add(id, developmentName));
    }

    public void PlayerLeft(PlayerLeftCommand command, ReadOnlySpan<byte> payload)
    {
        if (command.PlayerId == Guid.Empty || !payload.IsEmpty)
            throw new InvalidDataException("Invalid roster departure.");

        Volatile.Write(ref onlinePlayers, onlinePlayers.Remove(command.PlayerId));
    }

    public void ObservePlayerEnt(Guid playerId)
    {
        lock (entGate)
        {
            if (playerEnts.Count < ProtocolLimits.MaxPresencePlayers)
                playerEnts.Add(playerId);
        }
    }

    public void ForgetPlayerEnt(Guid playerId)
    {
        lock (entGate)
            playerEnts.Remove(playerId);
    }

    public bool IsEntPresent(Guid playerId)
    {
        lock (entGate)
            return playerEnts.Contains(playerId);
    }

    public Guid[] CaptureEnts()
    {
        lock (entGate)
            return [.. playerEnts];
    }

    public void CopyEnts(List<Guid> destination)
    {
        destination.Clear();

        lock (entGate)
        {
            foreach (Guid playerId in playerEnts)
                destination.Add(playerId);
        }
    }

    public void SetPlayerListOpen(bool open) => Volatile.Write(ref playerListOpen, open ? 1 : 0);

    public void Publish(IReadOnlyDictionary<Guid, PlayerIdentitySnapshot> snapshots) =>
        Volatile.Write(ref players, snapshots.ToFrozenDictionary());
}
