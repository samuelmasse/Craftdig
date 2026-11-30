namespace Craftdig;

[Server]
public class ServerRegisterHandlersAction(
    Log log,
    ServerNetLoop loop,
    ServerDefaults defaults,
    ServerAuth auth,
    ServerAuthReceiver authReceiver,
    ServerPresenceReceiver presenceReceiver,
    ServerStatusReceiver statusReceiver)
{
    public void Run()
    {
        loop.Register<PongCommand>(static (socket, pong) => socket.ServerState.PingProbe.Receive(pong));
        loop.Register<ServerStatusCommand>(statusReceiver.Receive);

        loop.RegisterRaw<BeginAuthCommand>(authReceiver.BeginAuth);
        loop.RegisterRaw<CompleteAuthCommand>(authReceiver.CompleteAuth);

        if (defaults.NoAuth)
            loop.Register<NoAuthCommand, byte>(authReceiver.NoAuth);

        loop.RegisterRaw<PresenceChallengeCommand>(presenceReceiver.Challenge);
        loop.RegisterRaw<PresenceProofCommand>(presenceReceiver.Proof);

        RegisterPlayer<SpawnPlayerCommand>(_ => new(Commands.SpawnPlayer));
        RegisterPlayer<DevCycleDimensionCommand>(_ => new(Commands.DevCycleDimension));
        RegisterPlayer<DimensionReadyCommand>(_ => new(Commands.DimensionReady));
        RegisterPlayer<MovePlayerCommand>(cmd => new(Commands.MovePlayer) { Movement = cmd });
        RegisterPlayer<InventoryActionCommand>(cmd => new(Commands.InventoryAction) { Inventory = cmd });
        RegisterPlayer<ForgetChunkCommand>(cmd => new(Commands.ForgetChunk) { ChunkLocation = cmd.Cloc });
    }

    private void RegisterPlayer<C>(Func<C, ServerPlayerCommand> command) where C : unmanaged, ICommand =>
        loop.Register<C>((ns, cmd) =>
        {
            if (!auth.AuthorizeGameplay(ns))
            {
                if (ns.Connected)
                {
                    log.Warn("Socket {0} tried to perform an authenticated action before authenticating", ns.Tag);
                    ns.Disconnect();
                }

                return;
            }

            if (!ns.ServerState.PlayerCommands.TryEnqueue(command(cmd)))
            {
                log.Warn("Socket {0} exceeded the pending player command limit; disconnecting", ns.Tag);
                ns.Disconnect();
            }
        });
}
