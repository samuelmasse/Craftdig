namespace Craftdig;

[WorldLoader]
public class WorldUniverseLoader(WorldUniverse universe, WorldEntArena entArena, WorldTimeLoader timeLoader)
{
    public void Run(EntRegionState region)
    {
        foreach (var ent in region.Ents)
        {
            if (!ent.IsUniverse)
                continue;

            universe.Bind(ent);
            timeLoader.Run();
            return;
        }

        universe.Bind(entArena.Alloc().Mutate()
            .IsUniverse(true)
            .Ent);
        timeLoader.Run();
    }
}
