namespace Craftdig;

[WorldLoader]
public class WorldModuleIndicesLoader(ModuleEnts ents, ModuleSaveFiles files, WorldPaths paths, WorldModuleIndicesMut moduleIndices)
{
    public void Run()
    {
        var names = new List<string>();
        var set = new HashSet<string>();
        var file = Path.Join(paths.Root, "Indices.txt");
        bool changed = false;

        using var reader = new StringReader(files.ReadText(file));

        while (reader.ReadLine() is { } line)
        {
            set.Add(line);
            names.Add(line);
        }

        if (names.Count == 0 || !string.IsNullOrEmpty(names[0]))
            throw new InvalidDataException($"Module index 0 must remain reserved in {file}.");

        foreach (var ent in ents.Span)
        {
            if (!set.Contains(ent.ModuleName))
            {
                names.Add(ent.ModuleName);
                changed = true;
            }
        }

        if (changed)
            files.WriteText(file, string.Join('\n', names) + "\n");

        moduleIndices.Apply([.. names]);
    }
}
