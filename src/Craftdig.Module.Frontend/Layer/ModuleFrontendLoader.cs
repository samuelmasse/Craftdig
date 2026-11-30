namespace Craftdig;

[ModuleLoader]
public class ModuleFrontendLoader(ModuleItemIcons icons)
{
    public void Run() => icons.Run();
}
