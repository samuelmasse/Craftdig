namespace Craftdig;

[Module]
public class ModuleSingleplayerListWorldsAction(
    Log log,
    AppPaths paths,
    ModuleReadWorldMetaAction readWorldMetaAction,
    ModuleReadWorldStateAction readWorldStateAction)
{
    public List<WorldEntry> Run()
    {
        var worlds = new List<WorldEntry>();
        Directory.CreateDirectory(paths.SavePath);

        foreach (var dir in Directory.GetDirectories(paths.SavePath))
        {
            if (Path.GetFileName(dir).EndsWith(".creating", StringComparison.Ordinal))
                continue;

            var worldPaths = new WorldPaths(dir);
            if (readWorldMetaAction.Preview(worldPaths) is not { } meta)
            {
                log.Warn("Skipping {0}: metadata or its save format is unreadable", dir);
                continue;
            }

            var state = readWorldStateAction.Read(worldPaths);
            worlds.Add(new(dir, worldPaths, meta, state));
        }

        worlds.Sort((a, b) => b.State.LastPlayed.CompareTo(a.State.LastPlayed));
        return worlds;
    }
}
