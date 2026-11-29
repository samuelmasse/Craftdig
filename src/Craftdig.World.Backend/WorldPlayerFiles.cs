namespace Craftdig;

[World]
public class WorldPlayerFiles(Log log, WorldPaths paths, ModuleSaveFiles files, WorldModuleIndices modules)
{
    private readonly string directory = Path.Join(paths.Root, "Players");
    private readonly Lock gate = new();
    private readonly Lock publishing = new();
    private readonly Dictionary<Guid, byte[]> pending = [];
    private Task? worker;

    public Guid LocalId()
    {
        if (Directory.Exists(directory))
        {
            foreach (string path in Directory.EnumerateFiles(directory, "*.player*").Order())
            {
                string name = Path.GetFileName(path);
                if (name.EndsWith(".bak", StringComparison.Ordinal))
                    name = Path.GetFileNameWithoutExtension(name);

                if (Path.GetExtension(name) == ".player" && Guid.TryParseExact(Path.GetFileNameWithoutExtension(name), "N", out var id))
                    return id;
            }
        }

        return Guid.NewGuid();
    }

    public string? Read(Guid id, out Ent dimension, out byte[]? record)
    {
        string path = PathFor(id);
        dimension = default;
        record = null;

        if (!File.Exists(path) && !File.Exists(path + ".bak"))
            return null;

        var bytes = ReadVerified(path);
        if (bytes == null)
        {
            bytes = ReadVerified(path + ".bak");
            if (bytes == null)
                return $"no intact player record for {path}";

            log.Warn("Restoring player {0} from {1}.bak", id, path);
            files.Replace(path, bytes);
        }

        int index = BinaryPrimitives.ReadInt32LittleEndian(bytes);
        if (!modules.Contains(index) || !modules[index].IsDimension)
            return $"unknown dimension {index} in {path}";

        dimension = modules[index];
        record = bytes;
        return null;
    }

    private byte[]? ReadVerified(string path)
    {
        if (!File.Exists(path))
            return null;

        var bytes = File.ReadAllBytes(path);
        if (bytes.Length <= sizeof(int) + sizeof(ulong))
            return null;

        var data = bytes.AsSpan(0, bytes.Length - sizeof(ulong));
        ulong expected = BinaryPrimitives.ReadUInt64LittleEndian(bytes.AsSpan(data.Length));
        return System.IO.Hashing.XxHash3.HashToUInt64(data) == expected ? bytes : null;
    }

    public void Schedule(Guid id, byte[] record)
    {
        lock (gate)
        {
            if (worker is { IsFaulted: true })
                worker.GetAwaiter().GetResult();

            pending[id] = record;
            worker ??= Task.Run(WritePending);
        }
    }

    public void Commit(Guid id, byte[] record)
    {
        lock (publishing)
        {
            lock (gate)
                pending.Remove(id);

            Directory.CreateDirectory(directory);
            Publish(id, record);
        }
    }

    public void Drain()
    {
        Task? active;
        lock (gate)
            active = worker;

        active?.GetAwaiter().GetResult();
    }

    private void WritePending()
    {
        Directory.CreateDirectory(directory);
        while (true)
        {
            // Claim and publish under the same lock so an older autosave cannot overtake travel.
            lock (publishing)
            {
                KeyValuePair<Guid, byte[]> next;
                lock (gate)
                {
                    if (pending.Count == 0)
                    {
                        worker = null;
                        return;
                    }

                    next = pending.First();
                    pending.Remove(next.Key);
                }

                Publish(next.Key, next.Value);
            }
        }
    }

    private void Publish(Guid id, Span<byte> record)
    {
        var data = record[..^sizeof(ulong)];
        BinaryPrimitives.WriteUInt64LittleEndian(record[data.Length..], System.IO.Hashing.XxHash3.HashToUInt64(data));
        var path = PathFor(id);
        files.Replace(path, record, path + ".bak");
    }

    private string PathFor(Guid id) => Path.Join(directory, $"{id:N}.player");
}
