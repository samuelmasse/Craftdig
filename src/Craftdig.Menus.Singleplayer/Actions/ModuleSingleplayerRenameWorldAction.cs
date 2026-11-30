namespace Craftdig;

[Module]
public class ModuleSingleplayerRenameWorldAction(ModuleWriteWorldMetaAction writeWorldMetaAction)
{
    public void Run(WorldEntry world, string name)
    {
        string resolved = string.IsNullOrEmpty(name) ? world.Meta.Name : name;
        using var handle = world.Paths.OpenWriterLock();
        writeWorldMetaAction.Write(world.Meta with { Name = resolved }, world.Paths);
    }
}
