namespace Craftdig;

[Dimension]
public class DimensionSyncScope(WorldSyncScopes scopes)
{
    private readonly uint id = scopes.Take();

    public uint Id => id;
}
