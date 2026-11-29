namespace Craftdig;

[Module]
public class ModuleWriteWorldStateAction(ModuleSaveFiles files)
{
    public void Write(WorldState args, WorldPaths paths)
    {
        var state = Toml.FromModel(new WorldStateFile()
        {
            LastPlayed = args.LastPlayed.ToUnixTimeMilliseconds()
        }, new() { ConvertPropertyName = (s) => s });

        Directory.CreateDirectory(paths.Root);
        files.Replace(Path.Join(paths.Root, "State.toml"), Encoding.UTF8.GetBytes(state));
    }
}
