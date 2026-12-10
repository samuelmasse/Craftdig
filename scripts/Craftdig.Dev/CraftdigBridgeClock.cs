namespace Craftdig;

/// <summary>Dev-only clock controller driving singleplayer <see cref="WorldTick.Speed"/> and single-tick stepping.</summary>
public class CraftdigBridgeClock(CraftdigBridgeLookup lookup) : IBridgeClockControl
{
    private float savedSpeed = 1f;

    public BridgeClockState ReadState()
    {
        var world = lookup.FindActiveScope<WorldScope>();

        if (world == null)
            return BridgeClockState.Unavailable;

        var sim = lookup.FindService<WorldSingleplayerSimulation>(world);
        var tick = lookup.FindService<WorldTick>(world);
        var clock = lookup.FindService<WorldClock>(world);

        if (sim == null || tick == null || clock == null)
            return BridgeClockState.Unavailable;

        var playerScope = lookup.FindActiveScope<PlayerScope>();
        var common = playerScope != null ? lookup.FindService<PlayerCommonState>(playerScope) : null;
        var speedPaused = tick.Speed <= 0.0001f;
        var paused = speedPaused || (common?.Paused ?? false);
        var scale = speedPaused ? savedSpeed : tick.Speed;
        var seconds = Math.Round(clock.Time / tick.Rate, 3);
        return new(true, paused, scale, clock.Time, seconds);
    }

    public BridgeClockState Apply(BridgeClockCommand command)
    {
        var world = lookup.FindActiveScope<WorldScope>();

        if (world == null)
            return BridgeClockState.Unavailable;

        var sim = lookup.FindService<WorldSingleplayerSimulation>(world);
        var tick = lookup.FindService<WorldTick>(world);

        if (sim == null || tick == null)
            return BridgeClockState.Unavailable;

        var wasPaused = tick.Speed <= 0.0001f;

        if (command.TimeScale is > 0f)
        {
            savedSpeed = Math.Clamp(command.TimeScale.Value, 0.05f, 10f);

            if (!wasPaused || command.Paused == false)
                tick.Speed = savedSpeed;
        }

        if (command.Paused.HasValue)
        {
            if (command.Paused.Value)
            {
                if (tick.Speed > 0.0001f)
                    savedSpeed = tick.Speed;

                tick.Speed = 0f;
            }
            else tick.Speed = savedSpeed > 0.0001f ? savedSpeed : 1f;
        }

        if (command.StepTicks is > 0)
            StepTicks(sim, command.StepTicks.Value);

        return ReadState();
    }

    private void StepTicks(WorldSingleplayerSimulation sim, int count)
    {
        var playerScope = lookup.FindActiveScope<PlayerScope>();
        var session = playerScope != null ? lookup.FindService<PlayerSingleplayerSession>(playerScope) : null;

        if (session != null)
        {
            for (var i = 0; i < count; i++)
                session.StepImmediate(false);

            return;
        }

        for (var i = 0; i < count; i++)
            sim.Tick();
    }
}
