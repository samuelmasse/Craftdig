namespace Craftdig;

[Module]
public class ModuleFiles(AppFiles app, ModuleMods mods) : RootFiles(app, ResourceRoots(mods.Entries))
{
    private static string[] ResourceRoots(ReadOnlySpan<ModEntry> entries)
    {
        var roots = new string[entries.Length];
        for (var i = 0; i < entries.Length; i++)
            roots[i] = entries[i].Root;
        return roots;
    }
}
