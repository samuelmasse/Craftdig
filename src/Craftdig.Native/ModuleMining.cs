namespace Craftdig;

[Module]
public class ModuleMining
{
    private readonly List<OreDeposit> ores = [];

    public ReadOnlySpan<OreDeposit> Ores => CollectionsMarshal.AsSpan(ores);

    public void Add(OreDeposit ore) => ores.Add(ore);
}
