namespace Craftdig;

[WorldLoader]
public class WorldLoader(
    WorldEntIdxContext context,
    WorldEnts ents)
{
    public void Run()
    {
        context.AddIndex(ents.Remove).OnChange<Guid, WorldComponents.Id>(ents.Update);
    }
}
