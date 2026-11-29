namespace Craftdig;

[ModuleLoader]
public class ModuleUnloader(Log log, ModuleEntsMut ents)
{
    public void Run()
    {
        ents.Dispose();
        log.Info("Module unloaded");
    }
}
