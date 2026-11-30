namespace Craftdig;

[Module]
public class ModuleReturnToMenuAction(Action open)
{
    public void Run() => open();
}
