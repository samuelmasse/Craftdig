namespace Craftdig;

[Server]
public class ServerStatusReceiver(ServerConfig config, ServerSockets sockets)
{
    private readonly Lock gate = new();
    private StatusCache cache;

    public void Receive(NetSocket ns, ServerStatusCommand cmd)
    {
        ns.Send(new PongCommand { Ping = new PingCommand { Timestamp = cmd.Timestamp } });

        ns.Send(new ServerPopulationCommand()
        {
            MaxPlayers = config.MaxPlayers,
            CurrentPlayers = sockets.CountAuthenticated()
        });

        var (description, descriptionHash) = GetDescription();

        if (description != null && cmd.DescriptionHash != descriptionHash)
            ns.Send<ServerDescriptionCommand, byte>(description);

        var (icon, iconHash) = GetIcon();

        if (icon != null && cmd.IconHash != iconHash)
            ns.Send<ServerIconCommand, byte>(icon);

        ns.Send<ServerStatusDoneCommand>();
    }

    private (byte[]? Bytes, long Hash) GetDescription()
    {
        lock (gate)
        {
            if (!cache.DescriptionLoaded)
            {
                if (config.Description != null)
                {
                    cache.Description = Encoding.UTF8.GetBytes(config.Description);
                    cache.DescriptionHash = ContentHash(cache.Description);
                }

                cache.DescriptionLoaded = true;
            }

            return (cache.Description, cache.DescriptionHash);
        }
    }

    private (byte[]? Bytes, long Hash) GetIcon()
    {
        lock (gate)
        {
            if (!cache.IconLoaded)
            {
                var path = Path.Join(config.RootPath, "Icon.png");

                if (File.Exists(path))
                {
                    cache.Icon = File.ReadAllBytes(path);
                    cache.IconHash = ContentHash(cache.Icon);
                }

                cache.IconLoaded = true;
            }

            return (cache.Icon, cache.IconHash);
        }
    }

    private static long ContentHash(byte[] data) =>
        BinaryPrimitives.ReadInt64LittleEndian(SHA256.HashData(data));

    private struct StatusCache
    {
        public byte[]? Description;
        public long DescriptionHash;
        public bool DescriptionLoaded;
        public byte[]? Icon;
        public long IconHash;
        public bool IconLoaded;
    }
}
