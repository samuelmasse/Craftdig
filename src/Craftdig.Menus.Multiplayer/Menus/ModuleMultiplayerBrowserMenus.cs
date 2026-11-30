namespace Craftdig;

[Module]
public class ModuleMultiplayerBrowserMenus(
    ModuleMultiplayerAddServerMenu addServer,
    ModuleMultiplayerDeleteServerMenu deleteServer,
    ModuleMultiplayerConnectMenu connect,
    ModuleMultiplayerConnectingMenu connecting)
{
    public ModuleMultiplayerAddServerMenu AddServer => addServer;
    public ModuleMultiplayerDeleteServerMenu DeleteServer => deleteServer;
    public ModuleMultiplayerConnectMenu Connect => connect;
    public ModuleMultiplayerConnectingMenu Connecting => connecting;
}
