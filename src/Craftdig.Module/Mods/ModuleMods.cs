namespace Craftdig;

[Module]
public class ModuleMods(ReadOnlySpan<ModEntry> entries)
{
    private readonly ModEntry[] entries = [.. entries];

    public ReadOnlySpan<ModEntry> Entries => entries;
}
