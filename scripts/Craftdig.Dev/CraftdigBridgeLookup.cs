namespace Craftdig;

/// <summary>Scope graph lookup and formatting helpers shared by Craftdig's AlvorBridge providers.</summary>
public class CraftdigBridgeLookup(InjectorScopeGraph graph)
{
    public const long DefaultDayTicks = 24_000;

    public TScope? FindActiveScope<TScope>() where TScope : InjectorScope
    {
        var snap = graph.Snapshot(false);

        for (var i = snap.Nodes.Length - 1; i >= 0; i--)
        {
            if (graph.TryGetActiveScope(snap.Nodes[i].Id, out var scope) && scope is TScope match)
                return match;
        }

        return null;
    }

    public TChild? FindChildScope<TChild>(InjectorScope parent) where TChild : InjectorScope
    {
        var snap = graph.Snapshot(false);
        var parentId = FindScopeId(snap, parent);

        if (parentId == null)
            return null;

        for (var i = snap.Nodes.Length - 1; i >= 0; i--)
        {
            if (snap.Nodes[i].ParentId != parentId)
                continue;

            if (graph.TryGetActiveScope(snap.Nodes[i].Id, out var scope) && scope is TChild match)
                return match;
        }

        return null;
    }

    public TParent? FindAncestorScope<TParent>(InjectorScope scope) where TParent : InjectorScope
    {
        if (scope is TParent self)
            return self;

        var snap = graph.Snapshot(false);
        var current = FindScopeId(snap, scope);

        while (current != null)
        {
            var node = FindNode(snap, current.Value);

            if (node?.ParentId == null)
                return null;

            current = node.ParentId;

            if (graph.TryGetActiveScope(current.Value, out var ancestor) && ancestor is TParent match)
                return match;
        }

        return null;
    }

    public List<TScope> FindActiveScopes<TScope>() where TScope : InjectorScope
    {
        var snap = graph.Snapshot(false);
        List<TScope> result = [];

        for (var i = 0; i < snap.Nodes.Length; i++)
        {
            if (graph.TryGetActiveScope(snap.Nodes[i].Id, out var scope) && scope is TScope match)
                result.Add(match);
        }

        return result;
    }

    public T? FindService<T>(InjectorScope scope) where T : class =>
        FindService<T>(scope.SnapshotInstances());

    public T? FindService<T>(ReadOnlySpan<InjectorScopeInstance> instances) where T : class
    {
        for (var i = 0; i < instances.Length; i++)
        {
            if (instances[i].Instance is T match)
                return match;
        }

        return null;
    }

    public PlayerEnt? FindLocalPlayer(DimensionScope dimension)
    {
        var playerScope = FindChildScope<PlayerScope>(dimension);
        return playerScope != null ? FindService<PlayerEnt>(playerScope) : null;
    }

    public string ResolvePlayerName(InjectorScope scope, Guid playerId, bool isLocal)
    {
        var world = FindAncestorScope<WorldScope>(scope);
        var cache = world != null ? FindService<WorldIdentityCache>(world) : null;

        if (cache != null && cache.TryGet(playerId, out var snapshot))
        {
            if (!string.IsNullOrWhiteSpace(snapshot.Username))
                return snapshot.Username;

            if (!string.IsNullOrWhiteSpace(snapshot.DevelopmentName))
                return snapshot.DevelopmentName;
        }

        if (isLocal)
            return "Player";

        return playerId == Guid.Empty ? "Player" : $"Player {playerId.ToString("N")[..8]}";
    }

    public string FormatWorldTime(long ticks, long dayTicks)
    {
        var period = dayTicks > 0 ? dayTicks : DefaultDayTicks;
        var day = (ticks >= 0 ? ticks / period : -((-ticks + period - 1) / period)) + 1;
        var timeOfDay = ((ticks % period) + period) % period;
        var totalMinutes = (int)Math.Floor(((timeOfDay * 24.0 / period) + 6.0) % 24.0 * 60.0);
        return $"Day {day} · {totalMinutes / 60:00}:{totalMinutes % 60:00}";
    }

    public string FormatSlot(ItemSlot slot)
    {
        if (slot == default || slot.Item == default || slot.Count <= 0)
            return "Empty";

        var name = FormatEntName(slot.Item);
        var durability = slot.Item.HasDurability ? slot.Item.Durability : 0;

        if (slot.Damage > 0 && durability > 0)
            return $"{name} ({durability - slot.Damage}/{durability})";

        return slot.Count > 1 ? $"{name} ×{slot.Count}" : name;
    }

    public string FormatEntName(Ent ent)
    {
        if (ent == default)
            return "None";

        if (ent.HasName && !string.IsNullOrWhiteSpace(ent.Name))
            return ent.Name;

        if (ent.HasModuleName && !string.IsNullOrWhiteSpace(ent.ModuleName))
            return ent.ModuleName;

        return ent.ToString();
    }

    public string FormatVec3d(Vec3d v) =>
        string.Create(CultureInfo.InvariantCulture, $"({v.X:0.##}, {v.Y:0.##}, {v.Z:0.##})");

    public string FormatBytes(long bytes)
    {
        if (bytes >= 1024L * 1024L)
            return string.Create(CultureInfo.InvariantCulture, $"{bytes / (1024.0 * 1024.0):0.##} MB");

        if (bytes >= 1024L)
            return string.Create(CultureInfo.InvariantCulture, $"{bytes / 1024.0:0.#} KB");

        return $"{bytes} B";
    }

    public int CountUsedSlots(ItemSlot[]? slots, int limit)
    {
        if (slots == null)
            return 0;

        var count = 0;
        var length = Math.Min(slots.Length, limit);

        for (var i = 0; i < length; i++)
        {
            if (slots[i] != default && slots[i].Count > 0)
                count++;
        }

        return count;
    }

    private InjectorScopeId? FindScopeId(InjectorScopeGraphSnapshot snap, InjectorScope target)
    {
        for (var i = 0; i < snap.Nodes.Length; i++)
        {
            var id = snap.Nodes[i].Id;

            if (graph.TryGetActiveScope(id, out var candidate) && ReferenceEquals(candidate, target))
                return id;
        }

        return null;
    }

    private InjectorScopeGraphNodeSnapshot? FindNode(InjectorScopeGraphSnapshot snap, InjectorScopeId id)
    {
        for (var i = 0; i < snap.Nodes.Length; i++)
        {
            if (snap.Nodes[i].Id == id)
                return snap.Nodes[i];
        }

        return null;
    }
}
