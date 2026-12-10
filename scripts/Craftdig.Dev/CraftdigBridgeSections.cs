namespace Craftdig;

/// <summary>Exposes structured Craftdig runtime inspection sections across Module, World, Dimension, and Player scopes.</summary>
public class CraftdigBridgeSections(
    CraftdigBridgeCatalogSections catalog,
    CraftdigBridgePlaySections play,
    CraftdigBridgeLookup lookup) : IBridgeSectionProvider
{
    public void CollectSections(InjectorScope scope, List<BridgeSectionInfo> sections)
    {
        if (scope is ModuleScope)
        {
            sections.Add(new("catalog", "Catalog", "mixed"));
            return;
        }

        if (scope is WorldScope world)
        {
            sections.Add(new("world", "World", "kv"));
            sections.Add(new("dimensions", "Dimensions", "mixed"));

            if (lookup.FindService<WorldIdentityCache>(world) != null)
                sections.Add(new("roster", "Roster", "mixed"));

            return;
        }

        if (scope is DimensionScope)
        {
            sections.Add(new("dimension", "Dimension", "kv"));
            sections.Add(new("stations", "Stations", "mixed"));
            return;
        }

        if (scope is PlayerScope)
        {
            sections.Add(new("player", "Player", "kv"));
            sections.Add(new("inventory", "Inventory", "mixed"));
        }
    }

    public bool TryInspect(InjectorScope scope, long scopeId, string sectionName, out BridgeSectionData data)
    {
        if (scope is ModuleScope module && IsName(sectionName, "catalog"))
        {
            data = new(scopeId, "catalog", "Catalog", "mixed", catalog.BuildCatalogPayload(module));
            return true;
        }

        if (scope is WorldScope world)
            return TryInspectWorld(world, scopeId, sectionName, out data);

        if (scope is DimensionScope dimension)
            return TryInspectDimension(dimension, scopeId, sectionName, out data);

        if (scope is PlayerScope player)
            return TryInspectPlayer(player, scopeId, sectionName, out data);

        data = null!;
        return false;
    }

    private bool TryInspectWorld(WorldScope world, long scopeId, string name, out BridgeSectionData data)
    {
        if (IsName(name, "world"))
        {
            data = new(scopeId, "world", "World", "kv", catalog.BuildWorldPayload(world));
            return true;
        }

        if (IsName(name, "dimensions"))
        {
            data = new(scopeId, "dimensions", "Dimensions", "mixed", catalog.BuildDimensionsPayload(world));
            return true;
        }

        if (IsName(name, "roster"))
        {
            data = new(scopeId, "roster", "Roster", "mixed", catalog.BuildRosterPayload(world));
            return true;
        }

        data = null!;
        return false;
    }

    private bool TryInspectDimension(DimensionScope dimension, long scopeId, string name, out BridgeSectionData data)
    {
        if (IsName(name, "dimension"))
        {
            data = new(scopeId, "dimension", "Dimension", "kv", play.BuildDimensionPayload(dimension));
            return true;
        }

        if (IsName(name, "stations"))
        {
            data = new(scopeId, "stations", "Stations", "mixed", play.BuildStationsPayload(dimension));
            return true;
        }

        data = null!;
        return false;
    }

    private bool TryInspectPlayer(PlayerScope player, long scopeId, string name, out BridgeSectionData data)
    {
        if (IsName(name, "player"))
        {
            data = new(scopeId, "player", "Player", "kv", play.BuildPlayerPayload(player));
            return true;
        }

        if (IsName(name, "inventory"))
        {
            data = new(scopeId, "inventory", "Inventory", "mixed", play.BuildInventoryPayload(player));
            return true;
        }

        data = null!;
        return false;
    }

    private bool IsName(string actual, string expected) =>
        actual.Equals(expected, StringComparison.OrdinalIgnoreCase);
}
