namespace Craftdig;

[Dimension]
public class DimensionPendingMovement(Log log, DimensionSockets sockets)
{
    public void Tick()
    {
        foreach (var ns in sockets.Span)
        {
            if (ns.DimensionState.SpawnPhase == PlayerSpawnPhase.Active)
                ProcessMovement(ns);
        }
    }

    private void ProcessMovement(NetSocket ns)
    {
        var dimState = ns.DimensionState;
        var ent = dimState.Player;
        var pending = ent.PendingMovement;

        if (pending == null)
            return;

        PaceInput(ns, ent, pending);
        var mov = ent.Movement;
        ConstructionStep constr = default;

        bool hasCommand = pending.TryDequeue(out var cmd);
        ent.AwaitingConstructionInput = !hasCommand;

        if (hasCommand)
        {
            var cmov = cmd.Movement;

            if (!IsFinite(cmov.Vector) || !IsFinite(cmov.LookAt))
            {
                log.Warn("Socket {0} sent non-finite movement values; disconnecting", ns.Tag);
                ns.Disconnect();
                return;
            }

            ApplyCommand(dimState, ent, ref mov, cmov);
            constr = cmd.Construction;
        }

        // A tick without a movement command must preserve the last held crouch input.
        mov.Crouch = dimState.CrouchHeld;
        ent.Movement = mov;
        ent.Construction = constr;
    }

    private static void ApplyCommand(DimensionSocketState dimState, EntMutIdx ent, ref MovementStep mov, MovementStep cmov)
    {
        if (cmov.Sprint != MovementAction.None)
            mov.Sprint = cmov.Sprint;

        if (cmov.Fly != MovementAction.None)
            mov.Fly = cmov.Fly;

        if (cmov.Jump)
            mov.Jump = true;

        mov.FlyUp = cmov.FlyUp;
        mov.FlyDown = cmov.FlyDown;
        dimState.CrouchHeld = cmov.Crouch;
        mov.Vector = cmov.Vector;

        if (cmov.LookAt != default)
        {
            mov.LookAt = cmov.LookAt;

            if (ent.LookAt != cmov.LookAt)
                ent.LookAt = cmov.LookAt;
        }
    }

    private void PaceInput(NetSocket ns, EntMutIdx ent, Queue<MovePlayerCommand> pending)
    {
        while (pending.Count > 12)
            pending.Dequeue();

        int ahead = pending.Count;

        if (log.Level >= LogLevel.Debug)
            log.Debug("{0} ahead by {1}", ent.Tag, ahead);

        if (ahead <= 2)
        {
            ent.PendingMovementWait = 0;
            return;
        }

        if (ent.PendingMovementWait > Wait(ahead))
        {
            ns.Send<SlowTickCommand>();
            ent.PendingMovementWait = 0;
        }

        ent.PendingMovementWait++;
    }

    private static bool IsFinite(Vec3 v) => float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z);

    private static int Wait(int ahead) => ahead switch
    {
        3 => 24,
        4 => 12,
        5 => 6,
        6 => 3,
        7 => 1,
        _ => 0
    };
}
