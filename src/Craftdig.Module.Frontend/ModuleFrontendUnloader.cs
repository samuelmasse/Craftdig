namespace Craftdig;

[ModuleLoader]
public class ModuleFrontendUnloader(ModuleGl gl)
{
    public void Run() => gl.Dispose();
}
