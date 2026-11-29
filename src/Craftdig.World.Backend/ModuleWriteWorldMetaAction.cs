namespace Craftdig;

[Module]
public class ModuleWriteWorldMetaAction(ModuleSaveFiles files)
{
    public void Create(WorldMeta args, WorldPaths paths)
    {
        var parent = Path.GetDirectoryName(Path.GetFullPath(paths.Root))!;
        var pending = new WorldPaths(Path.Join(parent, $".{Guid.NewGuid():N}.creating"));
        Directory.CreateDirectory(pending.Root);
        files.WriteText(Path.Join(pending.Root, "Components.txt"), "\n");
        files.WriteText(Path.Join(pending.Root, "Indices.txt"), "\n");
        Write(args, pending);
        Directory.Move(pending.Root, paths.Root);
    }

    public void Write(WorldMeta args, WorldPaths paths)
    {
        var metadata = Toml.FromModel(new WorldMetadataFile()
        {
            Name = args.Name,
            Seed = args.Seed,
            GameMode = args.GameMode.ModuleName,
            Difficulty = args.Difficulty.ModuleName
        }, new() { ConvertPropertyName = (s) => s });

        files.WriteText(Path.Join(paths.Root, "Metadata.toml"), metadata);
    }
}
