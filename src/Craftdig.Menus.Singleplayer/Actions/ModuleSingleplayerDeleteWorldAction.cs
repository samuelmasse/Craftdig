namespace Craftdig;

[Module]
public class ModuleSingleplayerDeleteWorldAction
{
    public void Run(WorldEntry world)
    {
        using (world.Paths.OpenWriterLock()) { }
        Directory.Delete(world.Dir, true);
    }
}
