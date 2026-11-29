namespace Craftdig;

[Module]
public class ModuleWoods(ModuleEntsMut ents)
{
    private readonly List<WoodFamily> families = [];

    public ReadOnlySpan<WoodFamily> All => CollectionsMarshal.AsSpan(families);

    public WoodFamily Register(string name, Ent dimension, int treeWeight)
    {
        var wood = new WoodFamily(name, dimension, treeWeight, ents.GetOrAdd(name + "LogBlock"), ents.GetOrAdd(name + "LeavesBlock"),
            ents.GetOrAdd(name + "PlanksBlock"), ents.GetOrAdd(name + "StickItem"), ents.GetOrAdd(name + "CraftingTableBlock"));
        families.Add(wood);
        return wood;
    }

    public (WoodFamily[] Species, int TotalWeight) ForDimension(Ent dimension)
    {
        var species = families.Where(wood => wood.Dimension == dimension).ToArray();
        return (species, species.Sum(wood => wood.TreeWeight));
    }
}
