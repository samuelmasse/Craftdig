namespace Craftdig;

[Dimension]
public class DimensionPendingMovement(Log log, DimensionSockets sockets)
{
    public void Tick()
    {
        foreach (var ns in sockets.Span)
        {
            if (ns.PlayerSpawnPhase == PlayerSpawnPhase.Active)
                ProcessMovement(ns);
        }
    }

    private void ProcessMovement(NetSocket ns)
    {
        var ent = ns.SocketPlayer;
        var pending = ent.PendingMovement;
        if (pending == null)
            return;

        PaceInput(ns, pending);
        var mov = ent.Movement;
        ConstructionStep constr = default;

        bool hasCommand = pending.TryDequeue(out var cmd);
        ent.AwaitingConstructionInput = !hasCommand;
        if (hasCommand)
        {
            var cmov = cmd.Movement;

            if (cmov.Sprint != MovementAction.None)
                mov.Sprint = cmov.Sprint;
            if (cmov.Fly != MovementAction.None)
                mov.Fly = cmov.Fly;
            if (cmov.Jump)
                mov.Jump = true;

            mov.FlyUp = cmov.FlyUp;
            mov.FlyDown = cmov.FlyDown;
            ns.CrouchHeld = cmov.Crouch;
            mov.Vector = cmov.Vector;
            if (cmov.LookAt != default)
            {
                mov.LookAt = cmov.LookAt;
                if (ent.LookAt != cmov.LookAt)
                    ent.LookAt = cmov.LookAt;
            }

            constr = cmd.Construction;
        }

        // A tick without a movement command must preserve the last held crouch input.
        mov.Crouch = ns.CrouchHeld;
        ent.Movement = mov;
        ent.Construction = constr;
    }

    private void PaceInput(NetSocket ns, Queue<MovePlayerCommand> pending)
    {
        while (pending.Count > 12)
            pending.Dequeue();

        int ahead = pending.Count;
        var ent = ns.SocketPlayer;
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

    private int Wait(int ahead) => ahead switch
    {
        3 => 24,
        4 => 12,
        5 => 6,
        6 => 3,
        7 => 1,
        _ => 0
    };
}
