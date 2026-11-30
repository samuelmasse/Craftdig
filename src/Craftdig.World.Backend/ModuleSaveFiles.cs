namespace Craftdig;

[Module]
public class ModuleSaveFiles(Log log)
{
    private const int HashDigits = 16;
    private const int HeaderSize = 2 + HashDigits + 1;

    public void Replace(string path, ReadOnlySpan<byte> data) => Replace(path, data, null);

    public void Replace(string path, ReadOnlySpan<byte> data, string? backup)
    {
        string pending = path + ".tmp";
        using (var handle = File.OpenHandle(pending, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            RandomAccess.Write(handle, data, 0);
            RandomAccess.FlushToDisk(handle);
        }

        if (backup != null && File.Exists(path))
            File.Replace(pending, path, backup);
        else File.Move(pending, path, true);
    }

    public void WriteText(string path, string text)
    {
        var bytes = new byte[HeaderSize + Encoding.UTF8.GetByteCount(text)];
        var payload = bytes.AsSpan(HeaderSize);
        Encoding.UTF8.GetBytes(text, payload);
        ulong hash = XxHash3.HashToUInt64(payload);
        Encoding.ASCII.GetBytes($"# {hash:X16}\n", bytes);

        // Both copies must contain every published index before records can use new IDs.
        Replace(path + ".bak", bytes);
        Replace(path, bytes);
    }

    public string? PreviewText(string path)
    {
        var bytes = ReadVerified(path) ?? ReadVerified(path + ".bak");
        return bytes == null ? null : Encoding.UTF8.GetString(bytes.AsSpan(HeaderSize));
    }

    public string ReadText(string path) => TryReadText(path) ??
        throw new InvalidDataException($"No intact copy of {path}. This save requires the checksummed world format.");

    private string? TryReadText(string path)
    {
        var bytes = ReadVerified(path);
        var backup = ReadVerified(path + ".bak");

        if (bytes != null)
        {
            if (backup == null)
            {
                log.Warn("Rebuilding the damaged or missing backup of {0}", path);
                Replace(path + ".bak", bytes);
            }
            else if (!bytes.AsSpan().SequenceEqual(backup))
            {
                // WriteText publishes .bak before the primary file, so a verified mismatch means .bak is newer.
                log.Warn("Reconciling {0} with its newer verified backup", path);
                Replace(path, backup);
                return Encoding.UTF8.GetString(backup.AsSpan(HeaderSize));
            }

            return Encoding.UTF8.GetString(bytes.AsSpan(HeaderSize));
        }

        if (backup == null)
            return null;

        log.Warn("Restoring {0} from its verified backup", path);
        Replace(path, backup);
        return Encoding.UTF8.GetString(backup.AsSpan(HeaderSize));
    }

    private byte[]? ReadVerified(string path)
    {
        if (!File.Exists(path))
            return null;

        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
        var bytes = new byte[stream.Length];
        stream.ReadExactly(bytes);
        if (bytes.Length < HeaderSize || !bytes.AsSpan().StartsWith("# "u8) || bytes[HeaderSize - 1] != (byte)'\n')
            return null;

        if (!ulong.TryParse(bytes.AsSpan(2, HashDigits), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ulong expected))
            return null;

        return XxHash3.HashToUInt64(bytes.AsSpan(HeaderSize)) == expected ? bytes : null;
    }
}
