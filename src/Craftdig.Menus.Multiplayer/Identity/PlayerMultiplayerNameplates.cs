namespace Craftdig;

[Player]
public class PlayerMultiplayerNameplates(
    RootSprites sprites,
    AppMonocraft monocraft,
    WorldIdentityCache identities,
    PlayerIdentityPresentation presentation,
    PlayerEntReplicas replicas,
    PlayerEnt player,
    PlayerNameplateCamera camera)
{
    // Monocraft's 1080-unit em contains nine 120-unit design pixels.
    private NameplateCache cache = new()
    {
        Font = monocraft[9],
        Labels = []
    };

    public void Draw()
    {
        var players = identities.Players;

        if (!ReferenceEquals(players, cache.PresentedPlayers))
            Refresh(players);

        if (cache.Labels.Count == 0 || !camera.BeginFrame())
            return;

        foreach (var (id, text, width, color) in cache.Labels)
        {
            if (!replicas.Contains(id))
                continue;

            var remote = replicas.Ent(id);

            if (!camera.TryProject(remote, cache.Font.Metrics.Height, out var point, out float height))
                continue;

            DrawLabel(point, height, text, width, color);
        }
    }

    private void Refresh(IReadOnlyDictionary<Guid, PlayerIdentitySnapshot> players)
    {
        cache.PresentedPlayers = players;
        presentation.Observe(players);
        cache.Labels.Clear();

        foreach (var snapshot in players.Values)
        {
            if (!snapshot.EntPresent || snapshot.PlayerId == player.Id)
                continue;

            var (text, color) = presentation.NameLabel(presentation.DisplayName(snapshot), snapshot.Status);
            cache.Labels.Add((snapshot.PlayerId, text, sprites.Batch.Measure(cache.Font, text), color));
        }
    }

    private void DrawLabel(Vec2 anchor, float height, string text, float width, Vec4 color)
    {
        float pixelsPerTexel = height / cache.Font.Metrics.Height;
        float padding = height * 0.1f;
        var size = new Vec2(width * pixelsPerTexel, height) + new Vec2(padding * 2);
        var topLeft = anchor - size * (0.5f, 1);

        if (!camera.IsVisible(topLeft, size))
            return;

        sprites.Batch.Draw(topLeft, size, (0, 0, 0, 0.6f));
        var baseline = topLeft + new Vec2(padding, padding + height * 0.5f);
        sprites.Batch.Write(cache.Font, text, baseline / pixelsPerTexel, color, 1 / pixelsPerTexel);
    }

    private struct NameplateCache
    {
        public FontSize Font;
        public List<(Guid PlayerId, string Text, float Width, Vec4 Color)> Labels;
        public IReadOnlyDictionary<Guid, PlayerIdentitySnapshot>? PresentedPlayers;
    }
}
