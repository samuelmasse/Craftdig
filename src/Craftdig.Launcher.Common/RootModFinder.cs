namespace Craftdig;

[Root]
public class RootModFinder
{
    public ReadOnlySpan<ModEntry> Find()
    {
        var root = AppContext.BaseDirectory;
        return File.ReadLines(Path.Join(root, "Load.txt"))
            .Select(line => line.Trim())
            .Where(name => name.Length != 0)
            .Select(name => LoadEntry(Path.Join(root, "Mods", name)))
            .ToArray();
    }

    private ModEntry LoadEntry(string directory)
    {
        var assemblies = Directory.GetFiles(directory, "*.dll");
        if (assemblies.Length != 1)
            throw new InvalidDataException($"Mod '{directory}' requires exactly one DLL, found {assemblies.Length}.");

        var assembly = Assembly.LoadFrom(assemblies[0]);
        var loaders = assembly.GetTypes().Where(type =>
            type.IsClass && !type.IsAbstract && !type.ContainsGenericParameters && type.IsAssignableTo(typeof(IModLoader))).ToArray();
        if (loaders.Length != 1)
            throw new InvalidDataException($"Mod '{directory}' requires exactly one IModLoader implementation, found {loaders.Length}.");

        return new(loaders[0], directory);
    }
}
