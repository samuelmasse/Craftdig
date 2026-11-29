namespace Craftdig;

[WorldLoader]
public class WorldModuleIndicesLoader(ModuleEnts ents, WorldPaths paths, ModuleSaveFiles files, WorldModuleIndicesMut moduleIndices)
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
