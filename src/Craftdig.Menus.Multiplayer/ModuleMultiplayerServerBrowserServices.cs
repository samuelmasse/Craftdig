namespace Craftdig;

[Module]
public class ModuleMultiplayerServerBrowserServices(
    ModuleMultiplayerServerList serverList,
    ModuleMultiplayerServerIcons serverIcons,
    ModuleMultiplayerServerPinger serverPinger,
    ModuleMultiplayerCredentials credentials,
    ModuleMultiplayerConnectAction connectAction,
    ModuleMultiplayerServerCache serverCache)
{
    public ReadOnlySpan<ServerEntry> Servers => serverList.Servers;
    public string? Email => credentials.Email;

    public void PrepareBrowser()
    {
        serverIcons.Clear();
        serverCache.Prune(serverList.Servers);
        serverPinger.PingAll(serverList.Servers);
    }

    public (string? Description, byte[]? Icon) LoadCached(ServerAddress address) =>
        (serverCache.LoadDescription(address), serverCache.LoadIcon(address));

    public ServerPingResult? PingResult(ServerAddress address) => serverPinger[address];
    public Texture? IconTexture(byte[] data) => serverIcons[data];
    public void StartConnect(ServerAddress address) => connectAction.Start(address);
    public void Logout() => credentials.Logout();
}
