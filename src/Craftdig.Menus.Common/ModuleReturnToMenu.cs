namespace Craftdig;

[Module]
public class ModuleReturnToMenu(Action open)
{
    public void Run() => open();
}
