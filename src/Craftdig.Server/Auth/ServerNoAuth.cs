namespace Craftdig;

[Server]
public class ServerNoAuth(
    Log log,
    ServerClientLimits clientLimits,
    ServerAuthGuards guards,
    ServerIdentitySessionEvents identitySessionEvents)
{
    public void Authenticate(NetSocket socket, ReadOnlySpan<byte> data)
    {
        if (Admit(socket, data) is not { } registration)
            return;

        if (!socket.TrySendRaw<ResultAuthCommand>([]))
        {
            RollBack(socket, registration);
            return;
        }

        registration.Activate();
        identitySessionEvents.Signal();
        clientLimits.Pulse();
    }

    private ServerPresenceRegistration? Admit(NetSocket socket, ReadOnlySpan<byte> data)
    {
        var state = socket.ServerState;

        lock (guards.AdmissionGate)
        {
            if (state.IsAuthenticated)
            {
                Reject(socket, "tried to re-authenticate");
                return null;
            }

            string? name = DevelopmentPlayerName.Decode(data);

            if (name == null)
            {
                Reject(socket, "sent an invalid no-auth development name");
                return null;
            }

            string uid = $"#{name}#";
            guards.DisconnectSocketsWithSameUid(uid);

            if (guards.GuardMaxPlayers(socket))
                return null;

            if (!identitySessionEvents.TryPublishUnverified(socket, out var registration))
            {
                Reject(socket, "could not register its unverified session with presence");
                return null;
            }

            state.IdentitySession = null;
            state.PresenceConnection = registration.Connection;
            state.AuthenticatedUid = uid;
            state.AuthenticatedUsername = name;
            state.IsAuthenticated = true;
            state.AuthChallenge = null;
            socket.Tag = uid;
            log.Info("Socket {0} no-auth authenticated as an unverified player", socket.Tag);
            return registration;
        }
    }

    private void RollBack(NetSocket socket, ServerPresenceRegistration registration)
    {
        var state = socket.ServerState;

        lock (guards.AdmissionGate)
        {
            state.IdentitySession = null;
            state.IsAuthenticated = false;
            state.AuthChallenge = null;
            state.AuthenticatedUid = null;
            state.AuthenticatedUsername = null;
        }

        registration.Connection.Cancel();
        log.Warn("Socket {0} could not enqueue the authentication result", socket.Tag);
        socket.Disconnect();
    }

    private void Reject(NetSocket socket, string reason)
    {
        log.Warn("Socket {0} {1}", socket.Tag, reason);
        socket.Disconnect();
    }
}
