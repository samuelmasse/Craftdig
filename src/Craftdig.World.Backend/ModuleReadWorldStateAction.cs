namespace Craftdig;

[Module]
public class ModuleReadWorldStateAction(Log log)
{
    public WorldState Read(WorldPaths paths)
    {
        var file = Path.Join(paths.Root, "State.toml");
        if (!File.Exists(file))
            return new(DateTimeOffset.UtcNow);

        string text = File.ReadAllText(file);
        if (Toml.TryToModel<WorldStateFile>(text, out var model, out _, null, new() { ConvertPropertyName = s => s }) &&
            model.LastPlayed is long timestamp && timestamp >= DateTimeOffset.MinValue.ToUnixTimeMilliseconds() &&
            timestamp <= DateTimeOffset.MaxValue.ToUnixTimeMilliseconds())
            return new(DateTimeOffset.FromUnixTimeMilliseconds(timestamp));

        log.Warn("Ignoring invalid last-played timestamp in {0}", file);
        return new(File.GetLastWriteTimeUtc(file));
    }
}
