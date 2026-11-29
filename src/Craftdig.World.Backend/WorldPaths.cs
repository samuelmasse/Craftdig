namespace Craftdig;

[World]
public record WorldPaths(string Root)
{
    public string Regions { get; } = Path.Join(Root, "Regions");
    public string Ents { get; } = Path.Join(Root, "Ents");

    public SafeFileHandle OpenWriterLock() =>
        File.OpenHandle(Path.Join(Root, "Session.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
}
