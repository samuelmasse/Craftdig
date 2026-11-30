namespace Craftdig;

[World]
public class WorldComponentIndicesFile
{
    private readonly ModuleSaveFiles files;
    private readonly string file;
    private readonly Dictionary<string, int> names = [];
    private readonly List<string> lines = [];
    private bool changed;

    public WorldComponentIndicesFile(ModuleSaveFiles files, WorldPaths paths)
    {
        this.files = files;
        file = Path.Join(paths.Root, "Components.txt");

        using var reader = new StringReader(files.ReadText(file));

        while (reader.ReadLine() is { } entry)
            lines.Add(entry);

        if (lines.Count == 0 || !string.IsNullOrEmpty(lines[0]))
            throw new InvalidDataException($"Component index 0 must remain reserved in {file}.");

        for (int i = 1; i < lines.Count; i++)
        {
            string line = lines[i];

            if (string.IsNullOrEmpty(line))
                continue;

            if (!names.TryAdd(line, i))
                throw new InvalidDataException($"Duplicate component name '{line}' in {file}.");
        }
    }

    public int GetOrAdd(string name)
    {
        if (names.TryGetValue(name, out int val))
            return val;

        val = lines.Count;
        lines.Add(name);
        names.Add(name, val);

        changed = true;
        return val;
    }

    public void Flush()
    {
        if (!changed)
            return;

        files.WriteText(file, string.Join('\n', lines) + "\n");
        changed = false;
    }
}
