namespace Craftdig;

[Server]
public class ServerAllowlist(ServerDefaults defaults, ServerConfig config)
{
    private readonly Lock gate = new();
    private readonly string file = Path.Join(config.RootPath, "Allowlist.txt");
    private HashSet<string>? set;

    public bool Allow(Guid playerId)
    {
        if (config.PublicServer)
            return true;

        lock (gate)
        {
            if (set == null)
                Read();

            return set!.Contains(playerId.ToString("D"));
        }
    }

    private void Read()
    {
        if (!File.Exists(file))
            Persist();

        var lines = File.ReadAllLines(file);
        set = [];

        foreach (var line in lines)
        {
            if (string.IsNullOrEmpty(line))
                continue;

            set.Add(line);
        }
    }

    private void Persist()
    {
        if (set == null)
        {
            set = [];

            foreach (var item in defaults.Allowlist)
                set.Add(item);
        }

        string[] arr = [.. set];
        arr.AsSpan().Sort(StringComparer.Ordinal);
        File.WriteAllLines(file, arr);
    }
}
