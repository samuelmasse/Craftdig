namespace Craftdig;

[World]
public record WorldPaths(string Root)
{
    private readonly string regions = Path.Join(Root, "Regions");
    private readonly string ents = Path.Join(Root, "Ents");

    public string Regions => regions;
    public string Ents => ents;

    public SafeFileHandle OpenWriterLock() =>
        File.OpenHandle(Path.Join(Root, "Session.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
}
