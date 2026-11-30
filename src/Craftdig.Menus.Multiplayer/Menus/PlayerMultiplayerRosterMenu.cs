namespace Craftdig;

[Player]
public class PlayerMultiplayerRosterMenu(
    RootText text,
    RootSprites sprites,
    RootUi ui,
    AppStyle s,
    AppSelector selector,
    WorldIdentityCache identityCache,
    WorldPingReceiver pings,
    PlayerIdentityPresentation presentation)
{
    public void Create(EntMut root)
    {
        IReadOnlyDictionary<Guid, PlayerIdentitySnapshot>? presentedPlayers = null;
        var ordered = new List<(PlayerIdentitySnapshot Snapshot, string Name)>();
        int rowCount = 0;

        Node(root, out var layer)
            .SizeRelativeV((1, 1));
        {
            Node(layer, out var roster)
                .SizeRelativeV((0, 0))
                .SizeF(() =>
                {
                    float height = HeaderHeight() + rowCount * RowHeight() + s.ItemSpacingS;
                    var available = Vec2.Max(layer.SizeR - new Vec2(s.ItemSpacing * 2), Vec2.Zero);
                    return Vec2.Min(available, (s.ItemWidthL * 2, height));
                })
                .AlignmentV(Alignment.Top | Alignment.Horizontal)
                .OffsetV((0, s.ItemSpacing))
                .ColorV((0.04f, 0.04f, 0.06f, 0.94f))
                .IsDisabledF(() => !identityCache.IsPlayerListOpen);
            {
                EntMut title;
                Node(roster, out var header)
                    .SizeRelativeV((1, 0))
                    .SizeF(() => (-s.ItemSpacingXL * 2, HeaderHeight()))
                    .AlignmentV(Alignment.Horizontal);
                {
                    Node(header, out title)
                        .Mutate(NameColumn);

                    Node(header, out var pingTitle)
                        .Mutate(PingColumn);
                    BindFitFont(pingTitle, () => "Server-reported ping", 24);
                }

                Node(roster, out var body)
                    .SizeRelativeV((1, 1))
                    .SizeF(() => (0, -HeaderHeight() - s.ItemSpacingS))
                    .OffsetF(() => (0, HeaderHeight()));
                selector.Create(body, out var list);

                var rows = NodesFor<Guid, (PlayerIdentitySnapshot Snapshot, string Name)>(
                    list,
                    entry => entry.Snapshot.PlayerId,
                    parent =>
                    {
                        Guid playerId = default;
                        string labelText = "";

                        Node(parent, out var row)
                            .SizeRelativeV((0, 0))
                            .SizeF(() => (Math.Max(0, body.SizeR.X - s.ItemSpacingXL * 2), RowHeight()));
                        {
                            Node(row, out var identity)
                                .Mutate(NameColumn);
                            BindFitFont(identity, () => labelText, s.FontSize);

                            Node(row, out var ping)
                                .Mutate(PingColumn);
                            BindFitFont(ping, () => FormatPing(playerId), 24);

                            return new(row, entry =>
                            {
                                playerId = entry.Snapshot.PlayerId;
                                var (formatted, color) = presentation.NameLabel(entry.Name, entry.Snapshot.Status);
                                labelText = formatted;
                                identity.Mutate().TextColorV(color);
                            });
                        }
                    });

                string titleText = "";
                BindFitFont(title, () => titleText, s.FontSize);

                roster.Mutate()
                    .RefreshIntervalV(TimeSpan.FromMilliseconds(200))
                    .OnRefreshF(() =>
                    {
                        var players = identityCache.Players;

                        if (ReferenceEquals(players, presentedPlayers))
                            return;

                        presentedPlayers = players;
                        presentation.Observe(players);
                        ordered.Clear();

                        foreach (var snapshot in players.Values)
                        {
                            if (snapshot.IsOnline)
                                ordered.Add((snapshot, presentation.DisplayName(snapshot)));
                        }

                        ordered.Sort((left, right) =>
                        {
                            int byName = StringComparer.OrdinalIgnoreCase.Compare(left.Name, right.Name);
                            return byName != 0 ? byName : left.Snapshot.PlayerId.CompareTo(right.Snapshot.PlayerId);
                        });

                        rowCount = ordered.Count;
                        titleText = presentation.RosterTitle(rowCount);
                        rows.Set(CollectionsMarshal.AsSpan(ordered));
                    });
            }
        }

        ReadOnlySpan<char> FormatPing(Guid playerId) => pings.Milliseconds(playerId) switch
        {
            null => "—",
            0 => "<1 ms",
            var ms => text.Format("{0} ms", ms),
        };

        bool StackColumns() => layer.SizeR.X < s.ItemWidth * 2;
        float RowHeight() => s.FontSize + s.ItemSpacing + (StackColumns() ? s.ItemSpacingXL : 0);
        float HeaderHeight() => RowHeight() + s.ItemSpacingS;

        void NameColumn(EntMut label) => label.Mutate()
            .Mutate(s.Text)
            .SizeRelativeF(() => StackColumns() ? (1, 0.5f) : (0.65f, 1))
            .TextAlignmentV(Alignment.Left | Alignment.Vertical);

        void PingColumn(EntMut label) => label.Mutate()
            .Mutate(s.Text)
            .SizeRelativeF(() => StackColumns() ? (1, 0.5f) : (0.35f, 1))
            .AlignmentV(Alignment.Right | Alignment.Bottom)
            .TextAlignmentV(Alignment.Right | Alignment.Vertical);

        void BindFitFont(EntMut label, Func<ReadOnlySpan<char>> value, int maxFontSize)
        {
            label.Mutate()
                .TextF(value)
                .TextGlyphAlignmentSnapV(1)
                .FontSizeF(() =>
                {
                    float width = label.SizeR.X - s.ItemSpacing;
                    float scale = ui.Scale.Scale;
                    var span = value();
                    int fontSize = maxFontSize;

                    while (fontSize > 4)
                    {
                        var font = s.Font.Size(Math.Max(1, (int)(fontSize * scale)));

                        if (sprites.Batch.Measure(font, span, scale) <= width * scale)
                            break;

                        fontSize -= 4;
                    }

                    return fontSize;
                });
        }
    }
}
