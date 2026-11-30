namespace Craftdig;

[Module]
public class ModuleTools
{
    private readonly List<ToolEntry> tools = [];

    public ReadOnlySpan<ToolEntry> All => CollectionsMarshal.AsSpan(tools);

    public void Add(ToolEntry tool) => tools.Add(tool);
}
