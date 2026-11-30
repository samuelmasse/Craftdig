namespace Craftdig;

[Dimension]
public class DimensionPositionStreamer(DimensionSockets sockets)
{
    public void Tick()
    {
        foreach (var ns in sockets.Span)
        {
            var dimState = ns.DimensionState;

            if (dimState.SpawnPhase != PlayerSpawnPhase.Active)
                continue;

            var player = dimState.Player;
            ns.Send(new PositionUpdateCommand()
            {
                Position = player.Position,
                Velocity = player.Velocity,
                LookAt = player.LookAt,
                IsFlying = player.IsFlying,
                IsSprinting = player.IsSprinting
            });
        }
    }
}
