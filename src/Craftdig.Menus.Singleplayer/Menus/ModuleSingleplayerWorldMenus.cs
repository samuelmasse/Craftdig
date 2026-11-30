namespace Craftdig;

[Module]
public class ModuleSingleplayerWorldMenus(
    ModuleSingleplayerNewWorldMenu newWorld,
    ModuleSingleplayerDeleteWorldMenu deleteWorld,
    ModuleSingleplayerEditWorldMenu editWorld)
{
    public ModuleSingleplayerNewWorldMenu New => newWorld;
    public ModuleSingleplayerDeleteWorldMenu Delete => deleteWorld;
    public ModuleSingleplayerEditWorldMenu Edit => editWorld;
}
