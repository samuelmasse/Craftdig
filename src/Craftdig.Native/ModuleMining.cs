namespace Craftdig;

[Module]
public class ModuleMining(ModuleEntsMut ents)
{
    private readonly List<OreDeposit> ores = [];
    private readonly List<(string Material, EntMut Item)> picks = [];

    public ReadOnlySpan<OreDeposit> Ores => CollectionsMarshal.AsSpan(ores);
    public ReadOnlySpan<(string Material, EntMut Item)> Picks => CollectionsMarshal.AsSpan(picks);

    public OreDeposit Ore(string name, string resource, int ceiling, int attempts, float radius)
    {
        var ore = new OreDeposit(name, ents.GetOrAdd(name + "OreBlock"), ents.GetOrAdd(resource + "Item"), ceiling, attempts, radius);
        ores.Add(ore);
        return ore;
    }

    public EntMut Pickaxe(string material)
    {
        var item = ents.GetOrAdd(material + "PickaxeItem");
        picks.Add((material, item));
        return item;
    }
}
