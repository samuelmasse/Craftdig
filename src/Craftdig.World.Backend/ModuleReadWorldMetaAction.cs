namespace Craftdig;

[Module]
public class ModuleReadWorldMetaAction(ModuleEnts ents, ModuleSaveFiles files)
{
    public WorldMeta Read(WorldPaths paths) => Parse(files.ReadText(Path.Join(paths.Root, "Metadata.toml"))) ??
        throw new InvalidDataException($"Invalid world metadata in {paths.Root}.");

    public WorldMeta? Preview(WorldPaths paths) => Parse(files.PreviewText(Path.Join(paths.Root, "Metadata.toml")));

    private WorldMeta? Parse(string? text)
    {
        if (text == null)
            return null;

        var options = new TomlModelOptions { ConvertPropertyName = s => s };
        if (!Toml.TryToModel<WorldMetadataFile>(text, out var model, out _, null, options))
            return null;

        if (model.Name == null || model.Seed == null || model.GameMode == null || model.Difficulty == null)
            return null;
        if (!ents.Contains(model.GameMode) || !ents.Contains(model.Difficulty))
            return null;

        return new(model.Name, model.Seed.Value, ents[model.GameMode], ents[model.Difficulty]);
    }
}
