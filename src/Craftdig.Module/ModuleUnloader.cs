namespace Craftdig;

[ModuleLoader]
public class ModuleUnloader(ModuleEntsMut ents)
{
    public void Run() => ents.Dispose();
}
