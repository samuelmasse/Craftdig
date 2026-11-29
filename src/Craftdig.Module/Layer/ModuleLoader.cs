namespace Craftdig;

[ModuleLoader]
public class ModuleLoader(
    Log log,
    ModuleMods mods,
    ModuleEnts ents,
    ModuleEntMutInjector entInjector,
    ModuleScope module,
    ModuleLoaderScope scope)
{
    public void Run()
    {
        module.Handler(entInjector);
        foreach (var entry in mods.Entries)
            ((IModLoader)scope.New(entry.Loader)).Load();

        log.Info("Loaded {0} ents", ents.Span.Length);
    }
}
