namespace Craftdig;

[Player]
public class PlayerMultiplayerDebugMenu(
    RootText text,
    AppControls controls,
    AppStyle s,
    WorldPingReceiver pingReceiver,
    PlayerEnt playerEnt,
    PlayerPosition playerPosition,
    PlayerPositionUpdateReceiver playerPositionUpdateReceiver,
    PlayerSlowTickReceiver slowTickReceiver)
{
    public void Create(EntMut root)
    {
        List<Func<ReadOnlySpan<char>>> lines =
        [
            () => text.Format("Ping: {0:0.0} ms", pingReceiver.Latency),
            () => text.Format("Tolerance: {0}", playerPosition.Tolerance),
            () => text.Format("Correcting: {0}", playerPosition.Correcting),
            () => text.Format("Matching: {0:0.0000}", playerPosition.Matching),
            () => text.Format("Slow: {0}", slowTickReceiver.Count),
            () => text.Format("Listen: {0}", playerPosition.Listen),
            () => text.Format("Debounce: {0}", playerPosition.Debounce),
            () => text.Format("Client: {0:0.00}", playerEnt.Position),
            () => text.Format("Server: {0:0.00}", playerPositionUpdateReceiver.Latest.Position),
        ];

        Node(root, out var list)
            .SizeInnerMaxRelativeV(s.Horizontal)
            .SizeInnerSumRelativeV(s.Vertical)
            .InnerLayoutV(InnerLayout.VerticalList)
            .IsDisabledV(true)
            .OnUpdateF(() =>
            {
                if (playerEnt.IsCreativePlayer && controls.TogglePositionCorrection.WasPressed)
                    playerPosition.Correcting = !playerPosition.Correcting;
            });
        {
            foreach (var line in lines)
            {
                Node(list)
                    .Mutate(s.Label)
                    .ColorV((0.5f, 0.5f, 0.5f, 0.5f))
                    .TextF(line);
            }

            for (int i = 0; i < playerPosition.Tolerance; i++)
            {
                int t = i;
                PositionUpdateCommand cachedCmd = default;
                double cachedDist = 0;

                Node(list)
                    .Mutate(s.Label)
                    .OnUpdateF(() =>
                    {
                        cachedCmd = t < playerPosition.Expected.Length ? playerPosition.Expected[t] : default;
                        double min = double.MaxValue;

                        foreach (var r in playerPosition.Received)
                        {
                            var dist = Vec3d.Distance(r.Position, cachedCmd.Position);

                            if (dist < min)
                                min = dist;
                        }

                        cachedDist = min;
                    })
                    .ColorF(() => cachedDist > playerPosition.Matching
                        ? (1, 0.5f, 0.5f, 0.5f)
                        : (0.5f, 0.5f, 0.5f, 0.5f))
                    .TextF(() => text.Format("{0:0.0000} : {1:0.00}", cachedDist, cachedCmd.Position));
            }
        }

        Node(root)
            .OnUpdateF(() =>
            {
                if (controls.ToggleMultiplayerDebug.WasPressed)
                    list.IsDisabledFV = !list.IsDisabledFV.Resolve();
            });
    }
}
