namespace Craftdig;

[Server]
public class ServerIdentitySessionEvents(ServerConfig config) : IDisposable
{
    private readonly Lock gate = new();
    private readonly int sessionCapacity = ValidateSessionCapacity(config.MaxPlayers);
    private AutoResetEvent? pulse = new(false);
    private InboxState state = new()
    {
        Registrations = [],
        Disconnections = [],
        Challenges = [],
        Proofs = [],
        ProofCounts = [],
        ReservedConnections = [],
        ReservedSessionIds = [],
        Accepting = true,
    };

    public bool TryPublishIdentity(
        NetSocket socket,
        ServerIdentitySessionSnapshot identity,
        bool refresh,
        out ServerPresenceRegistration registration)
    {
        registration = null!;
        var socketState = socket.ServerState;
        ServerPresenceConnection connection;

        if (refresh)
        {
            connection = socketState.PresenceConnection!;

            if (connection == null || connection.IsCanceled ||
                connection.Generation != socketState.ConnectionGeneration ||
                connection.SessionId != identity.Ticket.SessionId)
                return false;
        }
        else connection = new(socket, socketState.ConnectionGeneration, identity.Ticket.SessionId);

        var candidate = new ServerPresenceRegistration(connection, identity, refresh);

        lock (gate)
        {
            if (!state.Accepting || state.Registrations.Count >= sessionCapacity * 2 ||
                refresh && !state.ReservedConnections.Contains(connection) ||
                !refresh && !TryReserve(connection))
                return false;

            state.Registrations.Enqueue(candidate);
            pulse?.Set();
        }

        registration = candidate;
        return true;
    }

    public bool TryPublishUnverified(NetSocket socket, out ServerPresenceRegistration registration)
    {
        lock (gate)
        {
            if (!state.Accepting || state.Registrations.Count >= sessionCapacity * 2)
            {
                registration = null!;
                return false;
            }

            ServerPresenceConnection connection;

            do
            {
                connection = new(
                    socket,
                    socket.ServerState.ConnectionGeneration,
                    SessionId.CreateRandom());
            }
            while (state.ReservedSessionIds.Contains(connection.SessionId));

            if (!TryReserve(connection))
            {
                registration = null!;
                return false;
            }

            registration = new(connection, null, false);
            state.Registrations.Enqueue(registration);
            pulse?.Set();
        }

        return true;
    }

    public void PublishDisconnected(NetSocket socket)
    {
        if (socket.ServerState.PresenceConnection is not { } connection)
            return;

        connection.Cancel();

        lock (gate)
        {
            if (state.ReservedConnections.Remove(connection))
                state.ReservedSessionIds.Remove(connection.SessionId);

            if (state.Disconnections.Count < sessionCapacity * 2)
                state.Disconnections.Enqueue(connection);

            pulse?.Set();
        }
    }

    public bool TryPublishChallenge(ServerPresenceConnection connection, PresenceChallenge challenge)
    {
        lock (gate)
        {
            if (!state.Accepting || connection.IsCanceled)
                return false;

            if (state.Challenges.TryGetValue(connection, out var pending))
            {
                if (challenge.Sequence <= pending.Challenge.Sequence)
                    return true;
            }
            else if (state.Challenges.Count >= sessionCapacity)
                return false;

            state.Challenges[connection] = new(connection, challenge, Stopwatch.GetTimestamp());
            pulse?.Set();
        }

        return true;
    }

    public bool TryPublishProof(ServerPresenceConnection connection, PresenceProof proof)
    {
        lock (gate)
        {
            if (!state.Accepting || connection.IsCanceled)
                return false;

            var key = (connection, proof.RoundHash);

            if (state.Proofs.ContainsKey(key))
                return true;

            if (state.Proofs.Count >= sessionCapacity * ProtocolLimits.MaxPresenceActiveRounds ||
                state.ProofCounts.GetValueOrDefault(connection) >= ProtocolLimits.MaxPresenceActiveRounds)
                return false;

            state.Proofs.Add(key, new(connection, proof));
            state.ProofCounts[connection] = state.ProofCounts.GetValueOrDefault(connection) + 1;
            pulse?.Set();
        }

        return true;
    }

    public bool TryTakeRegistration([MaybeNullWhen(false)] out ServerPresenceRegistration registration)
    {
        lock (gate)
        {
            if (state.Registrations.Count == 0)
            {
                registration = null;
                return false;
            }

            registration = state.Registrations.Dequeue();
            return true;
        }
    }

    public bool TryTakeDisconnection([MaybeNullWhen(false)] out ServerPresenceConnection connection)
    {
        lock (gate)
        {
            if (state.Disconnections.Count == 0)
            {
                connection = null;
                return false;
            }

            connection = state.Disconnections.Dequeue();
            return true;
        }
    }

    public bool TryTakeChallenge(out ServerPresenceChallengeInput input)
    {
        lock (gate)
        {
            using var enumerator = state.Challenges.GetEnumerator();

            if (enumerator.MoveNext())
            {
                var item = enumerator.Current;
                input = item.Value;
                state.Challenges.Remove(item.Key);
                return true;
            }

            input = default;
            return false;
        }
    }

    public bool TryTakeProof(out ServerPresenceProofInput input)
    {
        lock (gate)
        {
            using var enumerator = state.Proofs.GetEnumerator();

            if (enumerator.MoveNext())
            {
                var item = enumerator.Current;
                input = item.Value;
                state.Proofs.Remove(item.Key);
                DecrementProofCount(item.Value.Connection);
                return true;
            }

            input = default;
            return false;
        }
    }

    public void Signal()
    {
        lock (gate)
            pulse?.Set();
    }

    public void Wait(TimeSpan timeout)
    {
        AutoResetEvent? handle;

        lock (gate)
            handle = pulse;

        handle?.WaitOne(timeout);
    }

    public ServerPresenceInboxDepths Depths()
    {
        lock (gate)
            return new(state.Registrations.Count + state.Disconnections.Count, state.Challenges.Count, state.Proofs.Count);
    }

    public void StopAccepting()
    {
        lock (gate)
        {
            state.Accepting = false;
            pulse?.Set();
        }
    }

    public void Dispose()
    {
        lock (gate)
        {
            state.Accepting = false;
            pulse?.Dispose();
            pulse = null;
        }
    }

    private bool TryReserve(ServerPresenceConnection connection)
    {
        if (state.ReservedConnections.Count >= sessionCapacity ||
            !state.ReservedSessionIds.Add(connection.SessionId))
            return false;

        state.ReservedConnections.Add(connection);
        return true;
    }

    private void DecrementProofCount(ServerPresenceConnection connection)
    {
        int remaining = state.ProofCounts[connection] - 1;

        if (remaining == 0)
            state.ProofCounts.Remove(connection);
        else state.ProofCounts[connection] = remaining;
    }

    private static int ValidateSessionCapacity(int configured)
    {
        if (configured is < 1 or > ProtocolLimits.MaxPresencePlayers)
            throw new InvalidDataException(
                $"MaxPlayers must be between 1 and {ProtocolLimits.MaxPresencePlayers}.");

        return configured;
    }

    private struct InboxState
    {
        public Queue<ServerPresenceRegistration> Registrations;
        public Queue<ServerPresenceConnection> Disconnections;
        public Dictionary<ServerPresenceConnection, ServerPresenceChallengeInput> Challenges;
        public Dictionary<(ServerPresenceConnection Connection, Hash256 RoundHash), ServerPresenceProofInput> Proofs;
        public Dictionary<ServerPresenceConnection, int> ProofCounts;
        public HashSet<ServerPresenceConnection> ReservedConnections;
        public HashSet<SessionId> ReservedSessionIds;
        public bool Accepting;
    }
}
