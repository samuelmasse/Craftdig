namespace Craftdig;

[Module]
public class ModuleWoods
{
    private readonly List<WoodFamily> families = [];

    public ReadOnlySpan<WoodFamily> All => CollectionsMarshal.AsSpan(families);

    public void Add(WoodFamily wood) => families.Add(wood);

    public (WoodFamily[] Species, int TotalWeight) ForDimension(Ent dimension)
    {
        int count = 0;
        int totalWeight = 0;

        foreach (var wood in families)
        {
            if (wood.Dimension != dimension)
                continue;

            count++;
            totalWeight += wood.TreeWeight;
        }

        var species = new WoodFamily[count];
        int index = 0;

        foreach (var wood in families)
        {
            if (wood.Dimension == dimension)
                species[index++] = wood;
        }

        return (species, totalWeight);
    }
}
