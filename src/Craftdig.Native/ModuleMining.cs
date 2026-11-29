namespace Craftdig;

[Module]
public class ModuleMining(ModuleEntsMut ents)
{
    private readonly List<OreDeposit> ores = [];

    public ReadOnlySpan<OreDeposit> Ores => CollectionsMarshal.AsSpan(ores);

    public OreDeposit Ore(string name, string resource, int ceiling, int attempts, float radius)
    {
        var ore = new OreDeposit(name, ents.GetOrAdd(name + "OreBlock"), ents.GetOrAdd(resource + "Item"), ceiling, attempts, radius);
        ores.Add(ore);
        return ore;
    }
}
