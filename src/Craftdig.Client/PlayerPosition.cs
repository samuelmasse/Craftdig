namespace Craftdig;

[Player]
public class PlayerPosition(
    WorldSocket socket,
    PlayerEnt ent,
    PlayerPositionUpdateReceiver positionUpdateReceiver)
{
    private const int ToleranceValue = 12;

    private ReconcileState state = new()
    {
        Expected = [],
        Received = [],
        Correcting = true,
        Matching = 1,
    };

    public ReadOnlySpan<PositionUpdateCommand> Expected => CollectionsMarshal.AsSpan(state.Expected);
    public ReadOnlySpan<PositionUpdateCommand> Received => CollectionsMarshal.AsSpan(state.Received);
    public int Tolerance => ToleranceValue;
    public ref bool Correcting => ref state.Correcting;
    public double Matching => state.Matching;
    public int Listen => state.Listen;
    public int Debounce => state.Debounce;

    public bool Prepare()
    {
        if (positionUpdateReceiver.Count == 0)
            return false;

        var server = positionUpdateReceiver.Latest;
        ApplyServerPosition(server);
        ent.PrevPosition = server.Position;
        ent.LookAt = server.LookAt;
        return true;
    }

    public void Tick()
    {
        state.Expected.Add(new()
        {
            Position = ent.Position,
            Velocity = ent.Velocity,
            IsFlying = ent.IsFlying,
            IsSprinting = ent.IsSprinting
        });

        if (state.Expected.Count > ToleranceValue)
            state.Expected.RemoveAt(0);

        if (positionUpdateReceiver.Count > 0)
        {
            state.Received.Add(positionUpdateReceiver.Latest);

            if (state.Received.Count > ToleranceValue)
                state.Received.RemoveAt(0);
        }

        if (positionUpdateReceiver.Count < ToleranceValue)
            state.Listen = 1;

        if (state.Listen == 0 && state.Correcting && state.Debounce == 0 && !HasMatchingCommand())
        {
            state.Listen = ToleranceValue;
            state.Debounce = ToleranceValue * 10;
            state.Matching = 1;

            // Intentionally add some latency
            var command = new MovePlayerCommand
            {
                Movement = new() { LookAt = ent.LookAt, Crouch = ent.IsCrouching }
            };
            socket.Send(command);
            socket.Send(command);
        }

        if (state.Listen > 0 && state.Received.Count > 0)
            ApplyServerPosition(state.Received[^1]);

        if (state.Debounce > 0)
            state.Debounce--;

        state.Matching = Math.Max(state.Matching * 0.97, 0.001);
    }

    public void Stream()
    {
        if (state.Listen > 0)
        {
            ent.Movement = new() { LookAt = ent.LookAt, Crouch = ent.Movement.Crouch };
            state.Listen--;
        }

        socket.Send(new MovePlayerCommand() { Movement = ent.Movement, Construction = ent.Construction });
        ent.Construction = default;
    }

    private bool HasMatchingCommand()
    {
        double min = double.PositiveInfinity;

        foreach (var command in state.Received)
        {
            foreach (var ex in state.Expected)
            {
                var dist = Vec3d.Distance(command.Position, ex.Position);

                if (dist < min)
                    min = dist;
            }
        }

        return min < state.Matching;
    }

    private void ApplyServerPosition(PositionUpdateCommand server)
    {
        ent.Position = server.Position;
        ent.Velocity = server.Velocity;
        ent.IsFlying = server.IsFlying;
        ent.IsSprinting = server.IsSprinting;
    }

    private struct ReconcileState
    {
        public List<PositionUpdateCommand> Expected;
        public List<PositionUpdateCommand> Received;
        public bool Correcting;
        public double Matching;
        public int Listen;
        public int Debounce;
    }
}
