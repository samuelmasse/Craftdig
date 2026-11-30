namespace Craftdig;

[Module]
public class ModuleMining
{
    private readonly List<OreDeposit> ores = [];

    public ReadOnlySpan<OreDeposit> Ores => CollectionsMarshal.AsSpan(ores);

    public void Add(OreDeposit ore) => ores.Add(ore);

    public OreDeposit[] ForDimension(Ent dimension)
    {
        int count = 0;

        foreach (var ore in ores)
        {
            if (ore.Dimension == dimension)
                count++;
        }

        var result = new OreDeposit[count];
        int index = 0;

        foreach (var ore in ores)
        {
            if (ore.Dimension == dimension)
                result[index++] = ore;
        }

        return result;
    }
}
